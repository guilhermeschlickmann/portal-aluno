using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAluno.Domain;
using PortalAluno.Features.Cursos.DTOs;
using PortalAluno.Infrastructure;

namespace PortalAluno.Features.Cursos;

[ApiController]
[Route("api/[controller]")]
public class CursosController : ControllerBase
{
    private readonly AppDbContext _context;

    public CursosController(AppDbContext context)
    {
        _context = context;
    }

    // ROTA 1: Listar Cursos (Público - sem [Authorize])
    [HttpGet]
    public async Task<IActionResult> ListarCursos()
    {
        // O AsNoTracking() deixa a leitura mais rápida
        var cursos = await _context.Cursos
            .AsNoTracking()
            .Select(c => new CursoResponse
            {
                Id = c.Id,
                Nome = c.Nome,
                Descricao = c.Descricao,
                CargaHoraria = c.CargaHoraria,
                ValorMensalidade = c.ValorMensalidade
            })
            .ToListAsync();

        return Ok(cursos);
    }

    // ROTA 2: Criar Curso (Protegido - exige token)
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CriarCurso([FromBody] CursoRequest request)
    {
        // Mapeia o DTO para a Entidade de Domínio
        var novoCurso = new Curso
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome,
            Descricao = request.Descricao,
            CargaHoraria = request.CargaHoraria,
            ValorMensalidade = request.ValorMensalidade
        };

        _context.Cursos.Add(novoCurso);
        await _context.SaveChangesAsync();

        // Retorna o próprio DTO de resposta (boa prática REST)
        var response = new CursoResponse
        {
            Id = novoCurso.Id,
            Nome = novoCurso.Nome,
            Descricao = novoCurso.Descricao,
            CargaHoraria = novoCurso.CargaHoraria,
            ValorMensalidade = novoCurso.ValorMensalidade
        };

        return CreatedAtAction(nameof(ListarCursos), new { id = novoCurso.Id }, response);
    }
}