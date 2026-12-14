using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using PortalAluno.Domain;
using PortalAluno.Features.Auth;
using PortalAluno.Features.Auth.DTOs;
using PortalAluno.Infrastructure;
using Xunit;

namespace PortalAluno.Tests.Features.Auth;

public class AuthControllerTests
{
    private readonly AppDbContext _context;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        // 1. Configura o banco em memória (não suja o banco real)
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _context = new AppDbContext(options);

        // 2. Configura o Mock do IConfiguration (necessário para o AuthController)
        var inMemorySettings = new Dictionary<string, string> {
            {"Jwt:SecretKey", "chave_super_secreta_para_testes_1234567890"},
            {"Jwt:Issuer", "PortalAluno"},
            {"Jwt:Audience", "PortalAlunoFrontend"}
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings!)
            .Build();

        // 3. Instancia o Controller
        _controller = new AuthController(_context, configuration);
    }

    [Fact]
    public async Task Registrar_DeveCriarUsuarioEAluno_QuandoDadosValidos()
    {
        // Arrange
        var request = new AlunoRegistroRequest
        {
            Nome = "Aluno Teste",
            Email = "aluno@teste.com",
            Cpf = "12345678901",
            DataNascimento = DateTime.UtcNow,
            Senha = "senha123",
            NumeroMatriculaIES = "2026-123"
        };

        // Act
        var result = await _controller.Registrar(request);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>(); // Status 201

        _context.Usuarios.Should().HaveCount(1);
        _context.Alunos.Should().HaveCount(1);

        var usuarioSalvo = await _context.Usuarios.FirstAsync();
        var alunoSalvo = await _context.Alunos.FirstAsync();

        usuarioSalvo.Email.Should().Be("aluno@teste.com");
        usuarioSalvo.Role.Should().Be("Aluno");
        usuarioSalvo.SenhaHash.Should().NotBe("senha123"); // Garante que a senha foi hasheada

        alunoSalvo.Nome.Should().Be("Aluno Teste");
        alunoSalvo.UsuarioId.Should().Be(usuarioSalvo.Id); // Garante o vínculo
    }

    [Fact]
    public async Task Login_DeveRetornarToken_QuandoCredenciaisValidas()
    {
        // Arrange: Primeiro, cria o usuário no banco
        await Registrar_DeveCriarUsuarioEAluno_QuandoDadosValidos();

        var request = new AlunoLoginRequest
        {
            Email = "aluno@teste.com",
            Senha = "senha123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>(); // Status 200
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();

        // Verifica se o token foi gerado na resposta
        var responseValue = okResult.Value as dynamic;
        ((string)responseValue.token).Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_DeveRetornarUnauthorized_QuandoSenhaIncorreta()
    {
        // Arrange
        await Registrar_DeveCriarUsuarioEAluno_QuandoDadosValidos();

        var request = new AlunoLoginRequest
        {
            Email = "aluno@teste.com",
            Senha = "senha_errada"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        result.Should().BeOfType<UnauthorizedObjectResult>(); // Status 401
    }
}