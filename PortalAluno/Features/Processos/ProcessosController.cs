using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAluno.Domain;
using PortalAluno.Features.Processos.DTOs;
using PortalAluno.Features.Processos.Events;
using PortalAluno.Features.Processos.Validators;
using PortalAluno.Infrastructure;
using System.Globalization;
using System.Text.Json;

namespace PortalAluno.Features.Processos;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProcessosController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly IWebHostEnvironment _environment;

    public ProcessosController(AppDbContext context, IPublishEndpoint publishEndpoint, IWebHostEnvironment environment)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _environment = environment;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> AbrirProcesso(
        [FromForm] ProcessoUploadRequest request,
        [FromForm] Dictionary<string, string> formFields)
    {
        // 1. Pega o ID do aluno logado
        var alunoIdStr = User.FindFirst("AlunoId")?.Value;
        if (string.IsNullOrEmpty(alunoIdStr)) return Unauthorized();
        var alunoId = Guid.Parse(alunoIdStr);

        // 2. Verifica o Tipo de Processo
        var tipoProcesso = await _context.TiposProcesso.FindAsync(request.TipoProcessoId);
        if (tipoProcesso == null)
            return BadRequest(new { mensagem = "Tipo de processo inválido." });

        // 3. Valida obrigatoriedade do documento
        if (tipoProcesso.RequerDocumento && request.Arquivo == null)
            return BadRequest(new { mensagem = "Este tipo de processo exige o envio de um documento." });

        // 4. Monta o JSON final (Híbrido)
        string jsonFinal;

        if (!string.IsNullOrWhiteSpace(request.DadosFormularioJson))
        {
            // Opção A: O Frontend enviou o JSON pronto
            jsonFinal = request.DadosFormularioJson;
        }
        else
        {
            // Opção B: O Swagger enviou os campos separados. Vamos montar o JSON dinamicamente.
            var dadosExtras = new Dictionary<string, object>();

            foreach (var kv in formFields)
            {
                // Ignora os campos padrão do form (já mapeados no DTO)
                if (kv.Key == "TipoProcessoId" || kv.Key == "Descricao" ||
                    kv.Key == "DadosFormularioJson" || kv.Key == "Arquivo") continue;

                var valor = kv.Value;

                // Tenta converter para int
                if (int.TryParse(valor, out var intVal))
                    dadosExtras[kv.Key] = intVal;
                // Tenta converter para decimal (para valores monetários)
                else if (decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out var decVal))
                    dadosExtras[kv.Key] = decVal;
                // Tenta converter para DateTime
                else if (DateTime.TryParse(valor, out var dateVal))
                    dadosExtras[kv.Key] = dateVal;
                // Se não for nenhum, mantém como string
                else
                    dadosExtras[kv.Key] = valor;
            }

            jsonFinal = JsonSerializer.Serialize(dadosExtras);
        }

        // 5. Limpa quebras de linha (Swagger pode enviar) e parseia
        jsonFinal = jsonFinal.Replace("\r\n", "").Replace("\n", "").Replace("\\\"", "\"").Trim();

        JsonElement dados;
        try
        {
            dados = JsonDocument.Parse(jsonFinal).RootElement;
        }
        catch (JsonException ex)
        {
            return BadRequest(new { mensagem = "JSON inválido.", erroReal = ex.Message, jsonRecebido = jsonFinal });
        }

        // 6. Valida os dados (Strategy)
        IProcessoValidator validador = tipoProcesso.Nome switch
        {
            "Atividades Complementares" => new AtividadeComplementarValidator(),
            _ => throw new NotImplementedException($"Validador não encontrado para {tipoProcesso.Nome}")
        };

        var erros = validador.Validar(dados);
        if (erros.Any())
            return BadRequest(new { mensagem = "Erros de validação.", erros });

        // 7. Salva o arquivo (se existir)
        string? caminhoDocumento = null;
        if (request.Arquivo != null && request.Arquivo.Length > 0)
        {
            var pastaUploads = Path.Combine(_environment.ContentRootPath, "uploads", "processos");
            if (!Directory.Exists(pastaUploads))
                Directory.CreateDirectory(pastaUploads);

            var nomeArquivo = $"{Guid.NewGuid()}_{Path.GetFileName(request.Arquivo.FileName)}";
            var caminhoCompleto = Path.Combine(pastaUploads, nomeArquivo);

            using (var stream = new FileStream(caminhoCompleto, FileMode.Create))
            {
                await request.Arquivo.CopyToAsync(stream);
            }

            caminhoDocumento = $"/uploads/processos/{nomeArquivo}";
        }

        // 8. Cria o processo
        var novoProcesso = new ProcessoAluno
        {
            Id = Guid.NewGuid(),
            AlunoId = alunoId,
            TipoProcessoId = request.TipoProcessoId,
            Descricao = request.Descricao,
            UrlDocumento = caminhoDocumento,
            DadosFormularioJson = jsonFinal, // Salva o JSON normalizado
            Status = StatusProcesso.Pendente,
            DataAbertura = DateTime.UtcNow
        };

        _context.ProcessosAluno.Add(novoProcesso);
        await _context.SaveChangesAsync();

        // 9. Publica na fila (RabbitMQ)
        await _publishEndpoint.Publish(new ProcessoAbertoEvent(novoProcesso.Id, alunoId, tipoProcesso.Nome));

        return Accepted(new
        {
            mensagem = "Processo aberto com sucesso! O ticket será gerado em instantes.",
            processoId = novoProcesso.Id,
            documento = caminhoDocumento,
            dadosSalvos = jsonFinal // Opcional, útil para debug
        });
    }
}