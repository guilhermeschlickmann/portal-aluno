# 001 — Identificar o aluno pelo claim AlunoId em Financeiro, Histórico e atualização de perfil

**Pedido original:** corrigir Financeiro, Histórico e atualização de perfil para identificar o aluno pelo claim AlunoId

## História
Como aluno, quero ver minhas mensalidades, pagar mensalidades, consultar meu histórico e atualizar meu perfil, para conseguir usar o autoatendimento. Hoje essas rotas me identificam pelo id de usuário (`sub`) em vez do id de aluno (`AlunoId`), então nunca encontram meus dados.

## Critérios de aceite

Premissa dos cenários: um aluno A tem `Usuario.Id` diferente de `Aluno.Id`, como acontece em todo cadastro feito por `POST /api/auth/registrar`. O token de A traz `sub = Usuario.Id` e `AlunoId = Aluno.Id`.

**Financeiro: listar**
- **CA1:** Dado que o aluno A tem 2 mensalidades em suas matrículas e o aluno B tem 1, quando A chama `GET /api/financeiro/mensalidades`, então a resposta é `200` com exatamente as 2 mensalidades de A (ids conferem) e nenhuma de B.
- **CA2:** Dado um aluno autenticado sem matrículas, quando chama `GET /api/financeiro/mensalidades`, então a resposta é `200` com lista vazia (`[]`). O comportamento atual de lista vazia é mantido.

**Financeiro: pagar**
- **CA3:** Dado que A tem uma mensalidade com status Pendente, quando A chama `POST /api/financeiro/mensalidades/{id}/pagar` com o id dela, então a resposta é `200` com `mensagem` e `dataPagamento`, e no banco a mensalidade passa a ter `Status = Pago` e `DataPagamento` em UTC preenchida.
- **CA4:** Dado uma mensalidade Pendente que pertence ao aluno B, quando A chama `POST /api/financeiro/mensalidades/{id}/pagar` com o id dela, então a resposta é `404` com `mensagem = "Mensalidade não encontrada."`, e no banco a mensalidade de B continua `Pendente` com `DataPagamento` nula.
- **CA5:** Dado que A tem uma mensalidade já paga, quando A chama `POST .../pagar` para ela, então a resposta é `400` com `mensagem = "Esta mensalidade já foi paga."` (comportamento atual mantido).
- **CA6:** Dado um id de mensalidade que não existe, quando A chama `POST .../pagar`, então a resposta é `404` com `mensagem = "Mensalidade não encontrada."`.

**Histórico**
- **CA7:** Dado que A tem matrículas com mensalidades e B também, quando A chama `GET /api/historico`, então a resposta é `200` só com as matrículas de A (`MatriculaId` conferem), cada uma com as suas mensalidades.
- **CA8:** Dado um aluno autenticado sem matrículas, quando chama `GET /api/historico`, então a resposta é `404` com `mensagem = "Nenhum histórico encontrado para este aluno."` (comportamento atual mantido).

**Perfil: atualizar**
- **CA9:** Dado o aluno A autenticado, quando chama `PUT /api/alunos/perfil` com `Nome` e `DataNascimento` válidos, então a resposta é `200` com `mensagem = "Perfil atualizado com sucesso!"`. No banco, o registro `Aluno` de A fica com o novo `Nome` e com `DataNascimento` em UTC, e o registro de B não muda.
- **CA10:** Dado o aluno A autenticado, quando chama `PUT /api/alunos/perfil` sem `Nome`, então a resposta é `400` (validação de `[Required]` do `[ApiController]`) e nada é alterado no banco.

**Token sem claim AlunoId (ex.: atendente) e sem autenticação**
- **CA11:** Dado um token válido sem o claim `AlunoId` (usuário com role `Atendente`), quando ele chama qualquer uma das 4 rotas (`GET /api/financeiro/mensalidades`, `POST /api/financeiro/mensalidades/{id}/pagar`, `GET /api/historico`, `PUT /api/alunos/perfil`), então a resposta é `401` e nada é alterado no banco. Isso segue o padrão já usado em `MatriculasController`, `ProcessosController` e `AlunosController.ObterPerfil`.
- **CA12:** Dado um token sem `AlunoId` cujo `sub` coincide com o `Aluno.Id` de algum aluno, quando ele chama qualquer uma das 4 rotas, então a resposta é `401` e nenhum dado desse aluno é retornado ou alterado. O `sub` não pode mais servir de fallback.
- **CA13:** Dado uma requisição sem token, quando qualquer uma das 4 rotas é chamada, então a resposta é `401`. O `[Authorize]` atual é mantido.

**Testes**
- **CA14:** Existem testes xUnit em `tests/PortalAluno.Tests/Features/Financeiro/FinanceiroControllerTests.cs`, `tests/PortalAluno.Tests/Features/Historico/HistoricoControllerTests.cs` e `tests/PortalAluno.Tests/Features/Alunos/AlunosControllerTests.cs`, todos com EF InMemory. Eles montam um `ClaimsPrincipal` com `sub` e `AlunoId` **diferentes** e cobrem os CA1 a CA12. `dotnet test PortalAluno.slnx` passa nesses testes. A falha já conhecida de `AuthControllerTests.Login_DeveRetornarToken_QuandoCredenciaisValidas` não entra nessa conta.

## Fora do escopo
- Extrair um helper ou extension de claims (ex.: `User.ObterAlunoId()`) para todos os controllers. É uma boa sugestão para uma história futura: o mesmo bloco `FindFirst("AlunoId")` + `Guid.Parse` hoje se repete em 4 controllers e passaria a se repetir em 6.
- Restringir as rotas por role com `[Authorize(Roles = "Aluno")]`. Fica para uma história futura (ver Decisões).
- Mudar o status de resposta para atendente (ex.: `403` em vez de `401`).
- Permitir que o atendente consulte o financeiro, o histórico ou o perfil de um aluno.
- Tratar claim `AlunoId` malformado (não-Guid) com resposta amigável. O token é assinado pela própria API, e os controllers que já funcionam também usam `Guid.Parse` direto.
- Mudar o formato de resposta das rotas, a regra do histórico vazio (404) ou a simulação de pagamento.
- Mudar o front-end (`Frontend/`). Ele já envia o mesmo token; a correção é só no back-end.
- Corrigir os problemas conhecidos do projeto de testes (caminho absoluto, `net10.0` x `net8.0`, teste de login com `dynamic`).

## Notas técnicas
- `PortalAluno/Features/Financeiro/FinanceiroController.cs`: `ListarMensalidades` (linhas 27-28) e `PagarMensalidade` (linhas 58-59) leem `ClaimTypes.NameIdentifier ?? JwtRegisteredClaimNames.Sub`. Devem passar a ler `User.FindFirst("AlunoId")`. O filtro `m.MatriculaCurso.AlunoId == alunoId` já está certo; só o valor de entrada está errado. O `using System.IdentityModel.Tokens.Jwt` pode ficar sem uso.
- `PortalAluno/Features/Historico/HistoricoController.cs`: `ObterHistorico` (linhas 26-27) tem o mesmo problema.
- `PortalAluno/Features/Alunos/AlunosController.cs`: `AtualizarPerfil` (linha 62) lê **só** `JwtRegisteredClaimNames.Sub`, sem o fallback de `NameIdentifier`, e procura `Alunos` por `a.Id == alunoId`, então sempre devolve 404. `ObterPerfil` (linha 28), no mesmo arquivo, já usa `"AlunoId"` e serve de referência.
- Referência de implementação correta: `MatriculasController` (linhas 30 e 83) e `ProcessosController` (linha 38), com `User.FindFirst("AlunoId")?.Value` e `Unauthorized()` quando o claim falta.
- Origem dos claims: `AuthController.GerarTokenJwt` (linhas 94-105). `sub = Usuario.Id` e `AlunoId = Aluno.Id`, este último só quando `usuario.Aluno != null`. O login faz `Include(u => u.Aluno)`, então todo aluno recebe o claim. `Program.cs` linha 69: `MapInboundClaims = false`, por isso `ClaimTypes.NameIdentifier` nunca existe no principal.
- Segurança: o fallback atual para `sub` é o próprio bug. Também é um risco, porque mistura dois espaços de ids. A correção precisa **remover** o fallback, e não acrescentar `AlunoId` antes dele (CA12).
- Testes: hoje só existe `tests/PortalAluno.Tests/Features/Auth/AuthControllerTests.cs`. Para instanciar os controllers nos testes, é preciso preencher `ControllerContext.HttpContext.User` com um `ClaimsPrincipal` montado à mão. Os cenários de "sem token" (CA13) dependem do middleware; nos testes unitários, bastam o `[Authorize]` presente na classe e a cobertura do CA11.
- Banco: sem mudança de modelo e sem migration. Eventos: nenhum.

## Decisões
- Token sem o claim `AlunoId` (ex.: atendente) recebe `401`, como está no CA11, seguindo o mesmo padrão de `MatriculasController` e `ProcessosController`. (Decisão do dono do produto.)
- Esta história **não** adiciona `[Authorize(Roles = "Aluno")]`. A restrição por role fica para uma história futura. (Decisão do dono do produto.)
