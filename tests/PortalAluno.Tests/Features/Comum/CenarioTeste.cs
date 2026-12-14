using FluentAssertions;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PortalAluno.Domain;
using PortalAluno.Features.Alunos;
using PortalAluno.Infrastructure;

namespace PortalAluno.Tests.Features.Comum;

/// <summary>
/// Dados de um aluno de teste: Usuario.Id (sub) é SEMPRE diferente de Aluno.Id (AlunoId),
/// como acontece em todo cadastro real.
/// </summary>
public record AlunoTeste(Guid UsuarioId, Guid AlunoId, string Nome);

public static class CenarioTeste
{
    public static AppDbContext CriarContexto(string nomeBanco, InMemoryDatabaseRoot raiz)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(nomeBanco, raiz)
            .ConfigureWarnings(w => w.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning))
            .Options;
        return new AppDbContext(options);
    }

    public static AlunoTeste CriarAluno(AppDbContext context, string nome)
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = $"{Guid.NewGuid():N}@teste.com",
            SenhaHash = "hash",
            Role = "Aluno",
            DataCadastro = DateTime.UtcNow
        };
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Cpf = "12345678901",
            DataNascimento = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            NumeroMatriculaIES = "2026-" + nome,
            UsuarioId = usuario.Id,
            Usuario = usuario
        };
        context.Usuarios.Add(usuario);
        context.Alunos.Add(aluno);
        context.SaveChanges();

        usuario.Id.Should().NotBe(aluno.Id, "o cenário exige sub diferente de AlunoId");
        return new AlunoTeste(usuario.Id, aluno.Id, nome);
    }

    public static MatriculaCurso CriarMatricula(AppDbContext context, Guid alunoId, string nomeCurso, DateTime dataMatricula)
    {
        var curso = new Curso
        {
            Id = Guid.NewGuid(),
            Nome = nomeCurso,
            Descricao = "Curso de teste",
            CargaHoraria = 100,
            ValorMensalidade = 500m
        };
        var matricula = new MatriculaCurso
        {
            Id = Guid.NewGuid(),
            AlunoId = alunoId,
            CursoId = curso.Id,
            Curso = curso,
            DataMatricula = dataMatricula,
            Status = StatusMatricula.Ativa
        };
        context.Cursos.Add(curso);
        context.Matriculas.Add(matricula);
        context.SaveChanges();
        return matricula;
    }

    public static Mensalidade CriarMensalidade(AppDbContext context, Guid matriculaId, StatusMensalidade status, DateTime vencimento)
    {
        var mensalidade = new Mensalidade
        {
            Id = Guid.NewGuid(),
            MatriculaCursoId = matriculaId,
            Valor = 500m,
            DataVencimento = vencimento,
            Status = status,
            DataPagamento = status == StatusMensalidade.Pago ? DateTime.UtcNow.AddDays(-1) : null
        };
        context.Mensalidades.Add(mensalidade);
        context.SaveChanges();
        return mensalidade;
    }

    public static ClaimsPrincipal PrincipalAluno(AlunoTeste aluno) =>
        Principal(new Claim("sub", aluno.UsuarioId.ToString()),
                  new Claim("AlunoId", aluno.AlunoId.ToString()),
                  new Claim("role", "Aluno"));

    /// <summary>Token de atendente: sem AlunoId. O sub pode ser escolhido (CA12).</summary>
    public static ClaimsPrincipal PrincipalSemAlunoId(Guid sub) =>
        Principal(new Claim("sub", sub.ToString()),
                  new Claim("role", "Atendente"));

    public static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "Test"));

    public static void DefinirUsuario(ControllerBase controller, ClaimsPrincipal principal)
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    /// <summary>Lê uma propriedade de um objeto anônimo serializando para JSON (sem dynamic).</summary>
    public static JsonElement LerPropriedade(object? valor, string nome)
    {
        var json = JsonSerializer.Serialize(valor);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty(nome).Clone();
    }
}

/// <summary>
/// Host HTTP em memória com o pipeline real do MVC (controllers da API, [ApiController], [Authorize]),
/// EF InMemory e um esquema de autenticação de teste. Não usa o Program.cs da API (que exige
/// Postgres, RabbitMQ e Elasticsearch, e cujo tipo Program não é público).
/// Sobe Kestrel em 127.0.0.1 numa porta aleatória.
/// Sem o header X-Test-Claims a requisição fica anônima (equivale a "sem token").
/// </summary>
public sealed class HostHttpTeste : IAsyncDisposable
{
    public const string HeaderClaims = "X-Test-Claims";

    private readonly WebApplication _app;
    public HttpClient Client { get; }

    private HostHttpTeste(WebApplication app, string endereco)
    {
        _app = app;
        Client = new HttpClient { BaseAddress = new Uri(endereco) };
    }

    public static async Task<HostHttpTeste> CriarAsync(string nomeBanco, InMemoryDatabaseRoot raiz)
    {
        var builder = WebApplication.CreateBuilder();
        // Kestrel real em porta efêmera: o TestServer 8.x é incompatível com o runtime ASP.NET Core 10 dos testes.
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddControllers().AddApplicationPart(typeof(AlunosController).Assembly);
        builder.Services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(nomeBanco, raiz)
            .ConfigureWarnings(w => w.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning)));
        builder.Services.AddAuthentication(AuthHandlerTeste.Esquema)
            .AddScheme<AuthenticationSchemeOptions, AuthHandlerTeste>(AuthHandlerTeste.Esquema, _ => { });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync();
        var endereco = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new HostHttpTeste(app, endereco);
    }

    /// <summary>Formato do header: "sub=guid;AlunoId=guid;role=Aluno".</summary>
    public static string MontarHeader(params (string tipo, string valor)[] claims) =>
        string.Join(";", claims.Select(c => $"{c.tipo}={c.valor}"));

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}

public sealed class AuthHandlerTeste : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Esquema = "Test";

    public AuthHandlerTeste(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HostHttpTeste.HeaderClaims, out var valor) || string.IsNullOrEmpty(valor))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = valor.ToString()
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(par => par.Split('=', 2))
            .Select(p => new Claim(p[0], p[1]));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Esquema));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Esquema)));
    }
}
