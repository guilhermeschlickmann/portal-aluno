using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Storage;
using PortalAluno.Domain;
using PortalAluno.Features.Historico;
using PortalAluno.Features.Historico.DTOs;
using PortalAluno.Infrastructure;
using PortalAluno.Tests.Features.Comum;
using Xunit;

namespace PortalAluno.Tests.Features.Historico;

public class HistoricoControllerTests
{
    private readonly string _nomeBanco = Guid.NewGuid().ToString();
    private readonly InMemoryDatabaseRoot _raiz = new();
    private readonly AppDbContext _context;
    private readonly HistoricoController _controller;

    private readonly AlunoTeste _alunoA;
    private readonly AlunoTeste _alunoB;
    private readonly MatriculaCurso _matriculaA1;
    private readonly MatriculaCurso _matriculaA2;
    private readonly MatriculaCurso _matriculaB;
    private readonly Mensalidade _mensA1a;
    private readonly Mensalidade _mensA1b;
    private readonly Mensalidade _mensA2;
    private readonly Mensalidade _mensB;

    public HistoricoControllerTests()
    {
        _context = CenarioTeste.CriarContexto(_nomeBanco, _raiz);

        _alunoA = CenarioTeste.CriarAluno(_context, "Aluno A");
        _alunoB = CenarioTeste.CriarAluno(_context, "Aluno B");

        _matriculaA1 = CenarioTeste.CriarMatricula(_context, _alunoA.AlunoId, "Curso A1", DateTime.UtcNow.AddMonths(-3));
        _matriculaA2 = CenarioTeste.CriarMatricula(_context, _alunoA.AlunoId, "Curso A2", DateTime.UtcNow.AddMonths(-1));
        _matriculaB = CenarioTeste.CriarMatricula(_context, _alunoB.AlunoId, "Curso B", DateTime.UtcNow.AddMonths(-2));

        _mensA1a = CenarioTeste.CriarMensalidade(_context, _matriculaA1.Id, StatusMensalidade.Pago, DateTime.UtcNow.AddDays(-30));
        _mensA1b = CenarioTeste.CriarMensalidade(_context, _matriculaA1.Id, StatusMensalidade.Pendente, DateTime.UtcNow.AddDays(1));
        _mensA2 = CenarioTeste.CriarMensalidade(_context, _matriculaA2.Id, StatusMensalidade.Pendente, DateTime.UtcNow.AddDays(5));
        _mensB = CenarioTeste.CriarMensalidade(_context, _matriculaB.Id, StatusMensalidade.Pendente, DateTime.UtcNow.AddDays(5));

        _context.ChangeTracker.Clear();
        _controller = new HistoricoController(_context);
    }

    // ---------- CA7 ----------
    [Fact]
    public async Task ObterHistorico_DeveRetornarSomenteMatriculasDoAlunoComSuasMensalidades_QuandoTokenTemAlunoIdDiferenteDoSub()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(_alunoA));

        // Act
        var result = await _controller.ObterHistorico();

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var historico = ok.Value.Should().BeAssignableTo<IEnumerable<HistoricoResponse>>().Subject.ToList();

        historico.Select(h => h.MatriculaId).Should().BeEquivalentTo(new[] { _matriculaA1.Id, _matriculaA2.Id });
        historico.Should().NotContain(h => h.MatriculaId == _matriculaB.Id);

        historico.Single(h => h.MatriculaId == _matriculaA1.Id).Mensalidades.Select(m => m.Id)
            .Should().BeEquivalentTo(new[] { _mensA1a.Id, _mensA1b.Id });
        historico.Single(h => h.MatriculaId == _matriculaA2.Id).Mensalidades.Select(m => m.Id)
            .Should().BeEquivalentTo(new[] { _mensA2.Id });
        historico.SelectMany(h => h.Mensalidades).Should().NotContain(m => m.Id == _mensB.Id);
    }

    // ---------- CA8 ----------
    [Fact]
    public async Task ObterHistorico_DeveRetornarNotFound_QuandoAlunoNaoTemMatriculas()
    {
        // Arrange
        var alunoSemMatricula = CenarioTeste.CriarAluno(_context, "Aluno C");
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(alunoSemMatricula));

        // Act
        var result = await _controller.ObterHistorico();

        // Assert
        var notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        CenarioTeste.LerPropriedade(notFound.Value, "mensagem").GetString()
            .Should().Be("Nenhum histórico encontrado para este aluno.");
    }

    // ---------- CA11 ----------
    [Fact]
    public async Task ObterHistorico_DeveRetornarUnauthorized_QuandoTokenNaoTemAlunoId()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(Guid.NewGuid()));

        // Act
        var result = await _controller.ObterHistorico();

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
    }

    // ---------- CA12 ----------
    [Fact]
    public async Task ObterHistorico_DeveRetornarUnauthorized_QuandoSubCoincideComAlunoIdESemClaimAlunoId()
    {
        // Arrange: sub = Aluno.Id de B (o fallback antigo devolveria o histórico de B)
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(_alunoB.AlunoId));

        // Act
        var result = await _controller.ObterHistorico();

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
    }

    // ---------- CA13 ----------
    [Fact]
    public void HistoricoController_DeveExigirAutorizacao_QuandoInspecionadoPorReflexao()
    {
        typeof(HistoricoController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Should().NotBeEmpty();
        typeof(HistoricoController).GetMethods()
            .SelectMany(m => m.GetCustomAttributes(typeof(AllowAnonymousAttribute), true))
            .Should().BeEmpty();
    }

    [Fact]
    public async Task ObterHistorico_DeveRetornar401_QuandoRequisicaoSemToken()
    {
        // Arrange
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);

        // Act
        var resposta = await host.Client.GetAsync("/api/historico");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ObterHistorico_DeveRetornar200ViaHttp_QuandoTokenTemAlunoId()
    {
        // Controle positivo do host de teste
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/historico");
        request.Headers.Add(HostHttpTeste.HeaderClaims,
            HostHttpTeste.MontarHeader(("sub", _alunoA.UsuarioId.ToString()), ("AlunoId", _alunoA.AlunoId.ToString())));

        var resposta = await host.Client.SendAsync(request);

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        (await resposta.Content.ReadAsStringAsync()).Should().Contain(_matriculaA1.Id.ToString())
            .And.NotContain(_matriculaB.Id.ToString());
    }
}
