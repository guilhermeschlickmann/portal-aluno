using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAluno.Features.Historico.DTOs;
using PortalAluno.Infrastructure;
using System.IdentityModel.Tokens.Jwt;

namespace PortalAluno.Features.Historico;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HistoricoController : ControllerBase
{
    private readonly AppDbContext _context;

    public HistoricoController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> ObterHistorico()
    {
        // 1. Pega o ID do aluno logado
        var alunoIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                      ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrEmpty(alunoIdStr)) return Unauthorized();
        var alunoId = Guid.Parse(alunoIdStr);

        // 2. Busca as matrículas com seus cursos e mensalidades
        var historico = await _context.Matriculas
            .AsNoTracking()
            .Include(m => m.Curso)
            .Include(m => m.Mensalidades)
            .Where(m => m.AlunoId == alunoId)
            .OrderByDescending(m => m.DataMatricula)
            .Select(m => new HistoricoResponse
            {
                MatriculaId = m.Id,
                NomeCurso = m.Curso.Nome,
                StatusMatricula = m.Status.ToString(),
                DataMatricula = m.DataMatricula,
                ValorMensalidadeCurso = m.Curso.ValorMensalidade,
                Mensalidades = m.Mensalidades
                    .OrderBy(men => men.DataVencimento)
                    .Select(men => new MensalidadeHistoricoResponse
                    {
                        Id = men.Id,
                        Valor = men.Valor,
                        DataVencimento = men.DataVencimento,
                        DataPagamento = men.DataPagamento,
                        Status = men.Status.ToString()
                    }).ToList()
            })
            .ToListAsync();

        if (historico == null || !historico.Any())
            return NotFound(new { mensagem = "Nenhum histórico encontrado para este aluno." });

        return Ok(historico);
    }
}