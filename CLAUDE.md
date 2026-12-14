# Portal do Aluno

API de autoatendimento do aluno: cadastro e login, cursos, matrículas, financeiro, histórico e abertura de **processos acadêmicos** (ex.: Atividades Complementares) com envio de comprovante. Projeto pessoal (POC).

## Estrutura

```
PortalAluno.slnx
PortalAluno/                 API ASP.NET Core (.NET 8)
  Program.cs                 DI, JWT, Serilog, MassTransit, CORS, Swagger
  Domain/                    Entidades (classes simples, sem lógica)
  Features/<Área>/           Vertical slice por área
    <Área>Controller.cs
    DTOs/                    <Nome>Request / <Nome>Response
    Events/                  Records publicados no RabbitMQ
    Validators/              Strategy por tipo de processo (IProcessoValidator)
    <Evento>Consumer.cs      Consumers do MassTransit
  Infrastructure/
    AppDbContext.cs
    Configurations/          IEntityTypeConfiguration<T> (uma por entidade)
  Migrations/                EF Core (gerado; não editar à mão)
  *.md / *.txt na raiz       Especificações de prompts de IA para análise de comprovantes
                             (Certificado Simples, Estágio, Classificador...). Não são código.
tests/PortalAluno.Tests/     xUnit + FluentAssertions + Moq + EF InMemory
Frontend/                    HTML/JS estático (servido em localhost:5500)
docs/historias/              Histórias escritas pelo agente PO
```

## Comandos

Rodar a partir desta pasta (onde está a `.slnx`):

```bash
dotnet build PortalAluno.slnx
dotnet test PortalAluno.slnx
dotnet run --project PortalAluno/PortalAluno.csproj --launch-profile http   # http://localhost:5045/swagger
docker compose -f PortalAluno/docker-compose.yml up -d                      # Postgres (5433) + RabbitMQ (5672/15672)
dotnet ef migrations add <Nome> --project PortalAluno                       # nova migration
```

A API precisa de Postgres e RabbitMQ no ar; os testes **não** (usam EF InMemory e instanciam controllers direto).

## Convenções

- **Idioma:** nomes de domínio, classes, métodos, mensagens e comentários em **português** (`AbrirProcesso`, `MatriculaCriadaEvent`, `mensagem`). Termos técnicos do framework ficam em inglês.
- **Controllers:** `[ApiController]`, `[Route("api/[controller]")]`, `[Authorize]` exceto em Auth. Injetam `AppDbContext` direto (sem camada de repositório/serviço).
- **Respostas de erro:** objeto anônimo com `mensagem` (e `erros` quando for lista): `BadRequest(new { mensagem = "..." })`.
- **Usuário logado:** claims do JWT, ex. `User.FindFirst("AlunoId")`. Roles: `"Aluno"`, `"Atendente"`.
- **EF Core:** configuração em `Infrastructure/Configurations/<Entidade>Configuration.cs`; tabelas em snake_case (`processos_aluno`); enums como `int`; JSON livre em coluna `jsonb`. Toda mudança de modelo exige migration.
- **Eventos:** `record` em `Features/<Área>/Events/`, publicado com `IPublishEndpoint`; consumer registrado em `Program.cs` (`AddConsumer` + `ReceiveEndpoint`).
- **Validação de processos:** cada tipo de processo tem um `IProcessoValidator`; o `switch` em `ProcessosController` escolhe pelo `TipoProcesso.Nome`.
- **Logs:** Serilog estático (`Log.Information("... {Campo}", valor)`) com templates estruturados, nunca interpolação.
- **Datas:** sempre UTC (`DateTime.UtcNow`, `.ToUniversalTime()`).
- **Testes:** um arquivo por controller/classe em `tests/PortalAluno.Tests/Features/<Área>/`, nome `Metodo_DeveX_QuandoY`, padrão Arrange/Act/Assert, FluentAssertions.

## Segredos

Nunca colocar senha, chave ou connection string em arquivo versionado.
- API: **User Secrets** (`dotnet user-secrets set ...` em `PortalAluno/`): `Jwt:SecretKey`, `ConnectionStrings:DefaultConnection`, `RabbitMq:Username`, `RabbitMq:Password`.
- Docker: `PortalAluno/.env` (modelo em `.env.example`).
- `PortalAluno/uploads/` guarda documentos de alunos e é ignorado pelo git.

## Problemas conhecidos

- `AuthControllerTests.Login_DeveRetornarToken_QuandoCredenciaisValidas` falha: lê `token` via `dynamic` de um tipo anônimo de outro assembly.
- `tests/PortalAluno.Tests.csproj` referencia a API por caminho absoluto (`C:\Users\...`), o que quebra em outra máquina ou no CI.
- Testes rodam em `net10.0` e a API em `net8.0`.

## Time de IA

`/feature <pedido>` executa o fluxo PO → Dev → Tester → Reviewer (agentes em `.claude/agents/`, orquestração em `.claude/skills/feature/SKILL.md`). Cada feature roda numa branch `feature/<slug>`. Nada é commitado ou enviado ao GitHub sem aprovação.
