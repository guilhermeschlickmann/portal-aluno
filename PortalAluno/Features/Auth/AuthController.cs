using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PortalAluno.Domain;
using PortalAluno.Features.Auth.DTOs;
using PortalAluno.Infrastructure;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PortalAluno.Features.Auth;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public AuthController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar([FromBody] AlunoRegistroRequest request)
    {
        var emailJaExiste = await _context.Usuarios.AnyAsync(u => u.Email == request.Email);
        if (emailJaExiste) return BadRequest(new { mensagem = "E-mail já cadastrado." });

        var cpfJaExiste = await _context.Alunos.AnyAsync(a => a.Cpf == request.Cpf);
        if (cpfJaExiste) return BadRequest(new { mensagem = "CPF já cadastrado." });

        // 1. Cria o Usuário
        var novoUsuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha),
            Role = "Aluno"
        };

        // 2. Cria o Aluno (Vinculado ao Usuário)
        var novoAluno = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome,
            Cpf = request.Cpf,
            DataNascimento = request.DataNascimento.ToUniversalTime(),
            NumeroMatriculaIES = request.NumeroMatriculaIES,
            UsuarioId = novoUsuario.Id
        };

        _context.Usuarios.Add(novoUsuario);
        _context.Alunos.Add(novoAluno);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(Registrar), new { id = novoAluno.Id }, new
        {
            mensagem = "Aluno cadastrado com sucesso!",
            id = novoAluno.Id
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] AlunoLoginRequest request)
    {
        var usuario = await _context.Usuarios
            .Include(u => u.Aluno)
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (usuario == null || !BCrypt.Net.BCrypt.Verify(request.Senha, usuario.SenhaHash))
            return Unauthorized(new { mensagem = "E-mail ou senha inválidos." });

        var token = GerarTokenJwt(usuario);

        return Ok(new
        {
            mensagem = "Login realizado com sucesso!",
            token = token,
            id = usuario.Aluno?.Id ?? usuario.Id,
            nome = usuario.Aluno?.Nome ?? "Atendente",
            role = usuario.Role
        });
    }

    private string GerarTokenJwt(Usuario usuario)
    {
        var secretKey = _configuration["Jwt:SecretKey"];
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
            new Claim(ClaimTypes.Role, usuario.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (usuario.Aluno != null)
        {
            claims.Add(new Claim("AlunoId", usuario.Aluno.Id.ToString()));
        }

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}