using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAluno.Domain;
using PortalAluno.Features.Financeiro.DTOs;
using PortalAluno.Infrastructure;
using System.IdentityModel.Tokens.Jwt;

namespace PortalAluno.Features.Financeiro;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FinanceiroController : ControllerBase
{
    private readonly AppDbContext _context;

    public FinanceiroController(AppDbContext context)
    {
        _context = context;
    }

    // ROTA 1: Listar mensalidades do aluno logado
    [HttpGet("mensalidades")]
    public async Task<IActionResult> ListarMensalidades()
    {
        var alunoIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                      ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrEmpty(alunoIdStr)) return Unauthorized();
        var alunoId = Guid.Parse(alunoIdStr);

        // Busca as mensalidades onde a matrícula pertence ao aluno logado
        var mensalidades = await _context.Mensalidades
            .AsNoTracking()
            .Include(m => m.MatriculaCurso) // Necessário para pegar o Curso abaixo
                .ThenInclude(mc => mc.Curso) // Necessário para pegar o Nome do Curso
            .Where(m => m.MatriculaCurso.AlunoId == alunoId)
            .Select(m => new MensalidadeResponse
            {
                Id = m.Id,
                MatriculaId = m.MatriculaCursoId,
                NomeCurso = m.MatriculaCurso.Curso.Nome,
                Valor = m.Valor,
                DataVencimento = m.DataVencimento,
                DataPagamento = m.DataPagamento,
                Status = m.Status.ToString()
            })
            .ToListAsync();

        return Ok(mensalidades);
    }

    // ROTA 2: Pagar uma mensalidade (Simulação)
    [HttpPost("mensalidades/{id}/pagar")]
    public async Task<IActionResult> PagarMensalidade(Guid id)
    {
        var alunoIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                      ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrEmpty(alunoIdStr)) return Unauthorized();
        var alunoId = Guid.Parse(alunoIdStr);

        // Busca a mensalidade garantindo que ela pertence ao aluno logado
        var mensalidade = await _context.Mensalidades
            .Include(m => m.MatriculaCurso)
            .FirstOrDefaultAsync(m => m.Id == id && m.MatriculaCurso.AlunoId == alunoId);

        if (mensalidade == null)
            return NotFound(new { mensagem = "Mensalidade não encontrada." });

        if (mensalidade.Status == StatusMensalidade.Pago)
            return BadRequest(new { mensagem = "Esta mensalidade já foi paga." });

        // Simula o pagamento
        mensalidade.Status = StatusMensalidade.Pago;
        mensalidade.DataPagamento = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { mensagem = "Mensalidade paga com sucesso!", dataPagamento = mensalidade.DataPagamento });
    }
}