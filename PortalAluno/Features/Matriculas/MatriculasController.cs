using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAluno.Domain;
using PortalAluno.Features.Matriculas.DTOs;
using PortalAluno.Features.Matriculas.Events; // <-- Necessário para o evento
using PortalAluno.Infrastructure;
using System.IdentityModel.Tokens.Jwt;

namespace PortalAluno.Features.Matriculas;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MatriculasController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint; // <-- Injetado

    public MatriculasController(AppDbContext context, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
    }

    [HttpPost]
    public async Task<IActionResult> RealizarMatricula([FromBody] MatriculaRequest request)
    {
        var alunoIdStr = User.FindFirst("AlunoId")?.Value;

        if (string.IsNullOrEmpty(alunoIdStr)) return Unauthorized();
        var alunoId = Guid.Parse(alunoIdStr);

        var curso = await _context.Cursos.FindAsync(request.CursoId);
        if (curso == null)
            return NotFound(new { mensagem = "Curso não encontrado." });

        var jaMatriculado = await _context.Matriculas
            .AnyAsync(m => m.AlunoId == alunoId && m.CursoId == request.CursoId && m.Status != StatusMatricula.Cancelada);

        if (jaMatriculado)
            return BadRequest(new { mensagem = "Você já possui uma matrícula ativa ou trancada neste curso." });

        var novaMatricula = new MatriculaCurso
        {
            Id = Guid.NewGuid(),
            AlunoId = alunoId,
            CursoId = request.CursoId,
            DataMatricula = DateTime.UtcNow,
            Status = StatusMatricula.Ativa
        };

        _context.Matriculas.Add(novaMatricula);
        await _context.SaveChangesAsync();

        // ========== AQUI ENTRA A FILA ==========
        // Publica o evento no RabbitMQ. O consumidor vai processar em background.
        await _publishEndpoint.Publish(new MatriculaCriadaEvent(
            novaMatricula.Id,
            alunoId,
            curso.Id,
            curso.ValorMensalidade,
            novaMatricula.DataMatricula
        ));
        // =======================================

        var response = new MatriculaResponse
        {
            Id = novaMatricula.Id,
            CursoId = curso.Id,
            NomeCurso = curso.Nome,
            DataMatricula = novaMatricula.DataMatricula,
            Status = novaMatricula.Status.ToString()
        };

        return CreatedAtAction(nameof(ListarMinhasMatriculas), new { id = novaMatricula.Id }, response);
    }

    [HttpGet]
    public async Task<IActionResult> ListarMinhasMatriculas()
    {
        var alunoIdStr = User.FindFirst("AlunoId")?.Value;

        if (string.IsNullOrEmpty(alunoIdStr)) return Unauthorized();
        var alunoId = Guid.Parse(alunoIdStr);

        var matriculas = await _context.Matriculas
            .AsNoTracking()
            .Where(m => m.AlunoId == alunoId)
            .Select(m => new MatriculaResponse
            {
                Id = m.Id,
                CursoId = m.CursoId,
                NomeCurso = m.Curso.Nome,
                DataMatricula = m.DataMatricula,
                Status = m.Status.ToString()
            })
            .ToListAsync();

        return Ok(matriculas);
    }
}