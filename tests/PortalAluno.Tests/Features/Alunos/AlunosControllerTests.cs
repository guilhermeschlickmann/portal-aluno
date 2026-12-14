using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PortalAluno.Features.Alunos;
using PortalAluno.Features.Alunos.DTOs;
using PortalAluno.Infrastructure;
using PortalAluno.Tests.Features.Comum;
using Xunit;

namespace PortalAluno.Tests.Features.Alunos;

public class AlunosControllerTests
{
    private readonly string _nomeBanco = Guid.NewGuid().ToString();
    private readonly InMemoryDatabaseRoot _raiz = new();
    private readonly AppDbContext _context;
    private readonly AlunosController _controller;

    private readonly AlunoTeste _alunoA;
    private readonly AlunoTeste _alunoB;
    private static readonly DateTime NascimentoOriginal = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public AlunosControllerTests()
    {
        _context = CenarioTeste.CriarContexto(_nomeBanco, _raiz);
        _alunoA = CenarioTeste.CriarAluno(_context, "Aluno A");
        _alunoB = CenarioTeste.CriarAluno(_context, "Aluno B");
        _context.ChangeTracker.Clear();
        _controller = new AlunosController(_context);
    }

    private AppDbContext NovoContextoLeitura() => CenarioTeste.CriarContexto(_nomeBanco, _raiz);

    private async Task VerificarAlunosInalterados()
    {
        using var leitura = NovoContextoLeitura();
        var a = await leitura.Alunos.SingleAsync(x => x.Id == _alunoA.AlunoId);
        var b = await leitura.Alunos.SingleAsync(x => x.Id == _alunoB.AlunoId);
        a.Nome.Should().Be("Aluno A");
        a.DataNascimento.Should().Be(NascimentoOriginal);
        b.Nome.Should().Be("Aluno B");
        b.DataNascimento.Should().Be(NascimentoOriginal);
    }

    // ---------- CA9 ----------
    [Fact]
    public async Task AtualizarPerfil_DeveAtualizarSomenteOAlunoLogadoEmUtc_QuandoDadosValidos()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(_alunoA));
        var nascimentoLocal = new DateTime(1995, 6, 15, 10, 0, 0, DateTimeKind.Local);
        var request = new AlunoAtualizarRequest { Nome = "Aluno A Atualizado", DataNascimento = nascimentoLocal };

        // Act
        var result = await _controller.AtualizarPerfil(request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        CenarioTeste.LerPropriedade(ok.Value, "mensagem").GetString().Should().Be("Perfil atualizado com sucesso!");

        using var leitura = NovoContextoLeitura();
        var a = await leitura.Alunos.SingleAsync(x => x.Id == _alunoA.AlunoId);
        a.Nome.Should().Be("Aluno A Atualizado");
        a.DataNascimento.Kind.Should().Be(DateTimeKind.Utc);
        a.DataNascimento.Should().Be(nascimentoLocal.ToUniversalTime());

        var b = await leitura.Alunos.SingleAsync(x => x.Id == _alunoB.AlunoId);
        b.Nome.Should().Be("Aluno B");
        b.DataNascimento.Should().Be(NascimentoOriginal);
    }

    // ---------- CA10 ----------
    [Fact]
    public void AlunoAtualizarRequest_DeveSerInvalido_QuandoNomeAusente()
    {
        // Arrange
        var request = new AlunoAtualizarRequest { Nome = null!, DataNascimento = DateTime.UtcNow };
        var resultados = new List<ValidationResult>();

        // Act
        var valido = Validator.TryValidateObject(request, new ValidationContext(request), resultados, true);

        // Assert
        valido.Should().BeFalse();
        resultados.Should().Contain(r => r.MemberNames.Contains(nameof(AlunoAtualizarRequest.Nome)));
    }

    [Fact]
    public async Task AtualizarPerfil_DeveRetornar400ENaoAlterar_QuandoNomeAusenteViaHttp()
    {
        // Arrange: pipeline real do MVC ([ApiController] faz a validação automática do modelo)
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/alunos/perfil")
        {
            Content = new StringContent("{\"dataNascimento\":\"1990-01-01T00:00:00Z\"}", Encoding.UTF8, "application/json")
        };
        request.Headers.Add(HostHttpTeste.HeaderClaims,
            HostHttpTeste.MontarHeader(("sub", _alunoA.UsuarioId.ToString()), ("AlunoId", _alunoA.AlunoId.ToString())));

        // Act
        var resposta = await host.Client.SendAsync(request);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await resposta.Content.ReadAsStringAsync()).Should().Contain("Nome");
        await VerificarAlunosInalterados();
    }

    [Fact]
    public async Task AtualizarPerfil_DeveRetornar200ViaHttp_QuandoDadosValidos()
    {
        // Controle positivo do host de teste: o mesmo PUT com Nome passa, então o 400 acima vem do Nome ausente.
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/alunos/perfil")
        {
            Content = new StringContent("{\"nome\":\"Via Http\",\"dataNascimento\":\"1990-01-01T00:00:00Z\"}", Encoding.UTF8, "application/json")
        };
        request.Headers.Add(HostHttpTeste.HeaderClaims,
            HostHttpTeste.MontarHeader(("sub", _alunoA.UsuarioId.ToString()), ("AlunoId", _alunoA.AlunoId.ToString())));

        var resposta = await host.Client.SendAsync(request);

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var leitura = NovoContextoLeitura();
        (await leitura.Alunos.SingleAsync(x => x.Id == _alunoA.AlunoId)).Nome.Should().Be("Via Http");
    }

    // ---------- CA11 ----------
    [Fact]
    public async Task AtualizarPerfil_DeveRetornarUnauthorizedENaoAlterar_QuandoTokenNaoTemAlunoId()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(Guid.NewGuid()));
        var request = new AlunoAtualizarRequest { Nome = "Invasor", DataNascimento = DateTime.UtcNow };

        // Act
        var result = await _controller.AtualizarPerfil(request);

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
        await VerificarAlunosInalterados();
    }

    // ---------- CA12 ----------
    [Fact]
    public async Task AtualizarPerfil_DeveRetornarUnauthorizedENaoAlterar_QuandoSubCoincideComAlunoIdESemClaimAlunoId()
    {
        // Arrange: sub = Aluno.Id de B (o código antigo atualizaria o perfil de B)
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(_alunoB.AlunoId));
        var request = new AlunoAtualizarRequest { Nome = "Invasor", DataNascimento = DateTime.UtcNow };

        // Act
        var result = await _controller.AtualizarPerfil(request);

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
        await VerificarAlunosInalterados();
    }

    // ---------- CA13 ----------
    [Fact]
    public void AlunosController_DeveExigirAutorizacao_QuandoInspecionadoPorReflexao()
    {
        typeof(AlunosController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Should().NotBeEmpty();
        typeof(AlunosController).GetMethods()
            .SelectMany(m => m.GetCustomAttributes(typeof(AllowAnonymousAttribute), true))
            .Should().BeEmpty();
    }

    [Fact]
    public async Task AtualizarPerfil_DeveRetornar401ENaoAlterar_QuandoRequisicaoSemToken()
    {
        // Arrange
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/alunos/perfil")
        {
            Content = new StringContent("{\"nome\":\"Invasor\",\"dataNascimento\":\"1990-01-01T00:00:00Z\"}", Encoding.UTF8, "application/json")
        };

        // Act
        var resposta = await host.Client.SendAsync(request);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await VerificarAlunosInalterados();
    }
}
