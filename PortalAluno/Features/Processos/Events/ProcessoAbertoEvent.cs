namespace PortalAluno.Features.Processos.Events;

public record ProcessoAbertoEvent(Guid ProcessoId, Guid AlunoId, string TipoProcessoNome);