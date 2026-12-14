using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PortalAluno.Domain;
using PortalAluno.Features.Financeiro;
using PortalAluno.Features.Financeiro.DTOs;
using PortalAluno.Infrastructure;
using PortalAluno.Tests.Features.Comum;
using Xunit;

namespace PortalAluno.Tests.Features.Financeiro;

public class FinanceiroControllerTests
{
    private readonly string _nomeBanco = Guid.NewGuid().ToString();
    private readonly InMemoryDatabaseRoot _raiz = new();
    private readonly AppDbContext _context;
    private readonly FinanceiroController _controller;

    private readonly AlunoTeste _alunoA;
    private readonly AlunoTeste _alunoB;
    private readonly Mensalidade _mensalidadeA1;
    private readonly Mensalidade _mensalidadeA2;
    private readonly Mensalidade _mensalidadeB;

    public FinanceiroControllerTests()
    {
        _context = CenarioTeste.CriarContexto(_nomeBanco, _raiz);

        _alunoA = CenarioTeste.CriarAluno(_context, "Aluno A");
        _alunoB = CenarioTeste.CriarAluno(_context, "Aluno B");

        var matriculaA = CenarioTeste.CriarMatricula(_context, _alunoA.AlunoId, "Curso A", DateTime.UtcNow.AddMonths(-2));
        var matriculaB = CenarioTeste.CriarMatricula(_context, _alunoB.AlunoId, "Curso B", DateTime.UtcNow.AddMonths(-1));

        _mensalidadeA1 = CenarioTeste.CriarMensalidade(_context, matriculaA.Id, StatusMensalidade.Pendente, DateTime.UtcNow.AddDays(10));
        _mensalidadeA2 = CenarioTeste.CriarMensalidade(_context, matriculaA.Id, StatusMensalidade.Pago, DateTime.UtcNow.AddDays(-20));
        _mensalidadeB = CenarioTeste.CriarMensalidade(_context, matriculaB.Id, StatusMensalidade.Pendente, DateTime.UtcNow.AddDays(10));

        _context.ChangeTracker.Clear();
        _controller = new FinanceiroController(_context);
    }

    private AppDbContext NovoContextoLeitura() => CenarioTeste.CriarContexto(_nomeBanco, _raiz);

    // ---------- CA1 ----------
    [Fact]
    public async Task ListarMensalidades_DeveRetornarSomenteAsMensalidadesDoAluno_QuandoTokenTemAlunoIdDiferenteDoSub()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(_alunoA));

        // Act
        var result = await _controller.ListarMensalidades();

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var lista = ok.Value.Should().BeAssignableTo<IEnumerable<MensalidadeResponse>>().Subject.ToList();
        lista.Select(m => m.Id).Should().BeEquivalentTo(new[] { _mensalidadeA1.Id, _mensalidadeA2.Id });
        lista.Should().NotContain(m => m.Id == _mensalidadeB.Id);
    }

    // ---------- CA2 ----------
    [Fact]
    public async Task ListarMensalidades_DeveRetornarListaVazia_QuandoAlunoNaoTemMatriculas()
    {
        // Arrange
        var alunoSemMatricula = CenarioTeste.CriarAluno(_context, "Aluno C");
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(alunoSemMatricula));

        // Act
        var result = await _controller.ListarMensalidades();

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeAssignableTo<IEnumerable<MensalidadeResponse>>().Which.Should().BeEmpty();
    }

    // ---------- CA3 ----------
    [Fact]
    public async Task PagarMensalidade_DeveMarcarComoPagaEmUtc_QuandoMensalidadePendentePertenceAoAluno()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(_alunoA));
        var antes = DateTime.UtcNow;

        // Act
        var result = await _controller.PagarMensalidade(_mensalidadeA1.Id);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        CenarioTeste.LerPropriedade(ok.Value, "mensagem").GetString().Should().NotBeNullOrWhiteSpace();
        CenarioTeste.LerPropriedade(ok.Value, "dataPagamento").ValueKind.Should().Be(System.Text.Json.JsonValueKind.String);

        using var leitura = NovoContextoLeitura();
        var salva = await leitura.Mensalidades.SingleAsync(m => m.Id == _mensalidadeA1.Id);
        salva.Status.Should().Be(StatusMensalidade.Pago);
        salva.DataPagamento.Should().NotBeNull();
        salva.DataPagamento!.Value.Kind.Should().Be(DateTimeKind.Utc);
        salva.DataPagamento.Value.Should().BeOnOrAfter(antes).And.BeOnOrBefore(DateTime.UtcNow);
    }

    // ---------- CA4 ----------
    [Fact]
    public async Task PagarMensalidade_DeveRetornarNotFoundENaoAlterar_QuandoMensalidadePertenceAOutroAluno()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(_alunoA));

        // Act
        var result = await _controller.PagarMensalidade(_mensalidadeB.Id);

        // Assert
        var notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        CenarioTeste.LerPropriedade(notFound.Value, "mensagem").GetString().Should().Be("Mensalidade não encontrada.");

        using var leitura = NovoContextoLeitura();
        var deB = await leitura.Mensalidades.SingleAsync(m => m.Id == _mensalidadeB.Id);
        deB.Status.Should().Be(StatusMensalidade.Pendente);
        deB.DataPagamento.Should().BeNull();
    }

    // ---------- CA5 ----------
    [Fact]
    public async Task PagarMensalidade_DeveRetornarBadRequest_QuandoMensalidadeJaFoiPaga()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(_alunoA));

        // Act
        var result = await _controller.PagarMensalidade(_mensalidadeA2.Id);

        // Assert
        var bad = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        CenarioTeste.LerPropriedade(bad.Value, "mensagem").GetString().Should().Be("Esta mensalidade já foi paga.");
    }

    // ---------- CA6 ----------
    [Fact]
    public async Task PagarMensalidade_DeveRetornarNotFound_QuandoMensalidadeNaoExiste()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalAluno(_alunoA));

        // Act
        var result = await _controller.PagarMensalidade(Guid.NewGuid());

        // Assert
        var notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        CenarioTeste.LerPropriedade(notFound.Value, "mensagem").GetString().Should().Be("Mensalidade não encontrada.");
    }

    // ---------- CA11 ----------
    [Fact]
    public async Task ListarMensalidades_DeveRetornarUnauthorized_QuandoTokenNaoTemAlunoId()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(Guid.NewGuid()));

        // Act
        var result = await _controller.ListarMensalidades();

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task PagarMensalidade_DeveRetornarUnauthorizedENaoAlterar_QuandoTokenNaoTemAlunoId()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(Guid.NewGuid()));

        // Act
        var result = await _controller.PagarMensalidade(_mensalidadeA1.Id);

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
        using var leitura = NovoContextoLeitura();
        var salva = await leitura.Mensalidades.SingleAsync(m => m.Id == _mensalidadeA1.Id);
        salva.Status.Should().Be(StatusMensalidade.Pendente);
        salva.DataPagamento.Should().BeNull();
    }

    // ---------- CA12 ----------
    [Fact]
    public async Task ListarMensalidades_DeveRetornarUnauthorized_QuandoSubCoincideComAlunoIdESemClaimAlunoId()
    {
        // Arrange: sub = Aluno.Id do aluno B (fallback antigo devolveria as mensalidades de B)
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(_alunoB.AlunoId));

        // Act
        var result = await _controller.ListarMensalidades();

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task PagarMensalidade_DeveRetornarUnauthorizedENaoPagar_QuandoSubCoincideComAlunoIdESemClaimAlunoId()
    {
        // Arrange
        CenarioTeste.DefinirUsuario(_controller, CenarioTeste.PrincipalSemAlunoId(_alunoB.AlunoId));

        // Act
        var result = await _controller.PagarMensalidade(_mensalidadeB.Id);

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
        using var leitura = NovoContextoLeitura();
        var deB = await leitura.Mensalidades.SingleAsync(m => m.Id == _mensalidadeB.Id);
        deB.Status.Should().Be(StatusMensalidade.Pendente);
        deB.DataPagamento.Should().BeNull();
    }

    // ---------- CA13 (pipeline HTTP real do MVC) ----------
    [Fact]
    public void FinanceiroController_DeveExigirAutorizacao_QuandoInspecionadoPorReflexao()
    {
        typeof(FinanceiroController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true)
            .Should().NotBeEmpty();
        typeof(FinanceiroController).GetMethods()
            .SelectMany(m => m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute), true))
            .Should().BeEmpty();
    }

    [Fact]
    public async Task ListarMensalidades_DeveRetornar401_QuandoRequisicaoSemToken()
    {
        // Arrange
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);

        // Act
        var resposta = await host.Client.GetAsync("/api/financeiro/mensalidades");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task PagarMensalidade_DeveRetornar401ENaoAlterar_QuandoRequisicaoSemToken()
    {
        // Arrange
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);

        // Act
        var resposta = await host.Client.PostAsync($"/api/financeiro/mensalidades/{_mensalidadeA1.Id}/pagar", null);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var leitura = NovoContextoLeitura();
        (await leitura.Mensalidades.SingleAsync(m => m.Id == _mensalidadeA1.Id)).Status.Should().Be(StatusMensalidade.Pendente);
    }

    [Fact]
    public async Task ListarMensalidades_DeveRetornar200ViaHttp_QuandoTokenTemAlunoId()
    {
        // Controle positivo do host de teste: garante que o 401 acima vem da falta de token,
        // e não de uma configuração quebrada do host.
        await using var host = await HostHttpTeste.CriarAsync(_nomeBanco, _raiz);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/financeiro/mensalidades");
        request.Headers.Add(HostHttpTeste.HeaderClaims,
            HostHttpTeste.MontarHeader(("sub", _alunoA.UsuarioId.ToString()), ("AlunoId", _alunoA.AlunoId.ToString())));

        var resposta = await host.Client.SendAsync(request);

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        var corpo = await resposta.Content.ReadAsStringAsync();
        corpo.Should().Contain(_mensalidadeA1.Id.ToString()).And.NotContain(_mensalidadeB.Id.ToString());
    }
}
