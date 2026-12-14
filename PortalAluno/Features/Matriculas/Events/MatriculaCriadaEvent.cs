namespace PortalAluno.Features.Matriculas.Events;

public record MatriculaCriadaEvent(
    Guid MatriculaId,
    Guid AlunoId,
    Guid CursoId,
    decimal ValorCurso,
    DateTime DataMatricula
);