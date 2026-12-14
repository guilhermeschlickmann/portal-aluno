using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAluno.Features.Alunos.DTOs;
using PortalAluno.Infrastructure;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace PortalAluno.Features.Alunos;

[ApiController]
[Route("api/[controller]")]
[Authorize] // <-- Dizemos que TODAS as rotas deste controller exigem token
public class AlunosController : ControllerBase
{
    private readonly AppDbContext _context;

    public AlunosController(AppDbContext context)
    {
        _context = context;
    }

    // ROTA 1: Buscar perfil
    [HttpGet("perfil")]
    public async Task<IActionResult> ObterPerfil()
    {
        // Pega o ID do aluno logado
        var alunoIdStr = User.FindFirst("AlunoId")?.Value;

        if (string.IsNullOrEmpty(alunoIdStr))
            return Unauthorized();

        var alunoId = Guid.Parse(alunoIdStr);

        // Busca o Aluno e INCLUI o Usuário para pegar o e-mail e a data de cadastro
        var aluno = await _context.Alunos
            .Include(a => a.Usuario) // <-- A MÁGICA ACONTECE AQUI
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == alunoId);

        if (aluno == null)
            return NotFound(new { mensagem = "Aluno não encontrado." });

        // Mapeia o DTO pegando os dados de Usuario onde for necessário
        var perfil = new AlunoPerfilResponse
        {
            Id = aluno.Id,
            Nome = aluno.Nome,
            Email = aluno.Usuario.Email, // <-- Vem do Usuario
            Cpf = aluno.Cpf,
            DataNascimento = aluno.DataNascimento,
            DataCadastro = aluno.Usuario.DataCadastro // <-- Vem do Usuario
        };

        return Ok(perfil);
    }

    // ROTA 2: Atualizar perfil
    [HttpPut("perfil")]
    public async Task<IActionResult> AtualizarPerfil([FromBody] AlunoAtualizarRequest request)
    {
        var alunoIdStr = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrEmpty(alunoIdStr)) return Unauthorized();

        var alunoId = Guid.Parse(alunoIdStr);

        // 1. Busca o aluno no banco (rastreado, para podermos salvar alterações)
        var aluno = await _context.Alunos.FirstOrDefaultAsync(a => a.Id == alunoId);

        if (aluno == null)
            return NotFound(new { mensagem = "Aluno não encontrado." });

        // 2. Atualiza os campos permitidos
        aluno.Nome = request.Nome;
        aluno.DataNascimento = request.DataNascimento.ToUniversalTime();

        // 3. Salva no banco
        await _context.SaveChangesAsync();

        return Ok(new { mensagem = "Perfil atualizado com sucesso!" });
    }
}