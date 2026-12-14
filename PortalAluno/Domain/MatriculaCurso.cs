namespace PortalAluno.Domain;

public enum StatusMatricula
{
    Ativa = 1,
    Trancada = 2,
    Concluida = 3,
    Cancelada = 4
}

public class MatriculaCurso
{
    public Guid Id { get; set; }

    public Guid AlunoId { get; set; }
    public Aluno Aluno { get; set; } = null!;

    public Guid CursoId { get; set; }
    public Curso Curso { get; set; } = null!;

    public DateTime DataMatricula { get; set; } = DateTime.UtcNow;
    public StatusMatricula Status { get; set; } = StatusMatricula.Ativa;

    // Propriedade de navegação: uma matrícula tem várias mensalidades
    public ICollection<Mensalidade> Mensalidades { get; set; } = new List<Mensalidade>();
}