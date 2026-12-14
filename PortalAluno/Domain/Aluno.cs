namespace PortalAluno.Domain;

public class Aluno
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty;
    public DateTime DataNascimento { get; set; }

    // Novos campos exclusivos de Aluno
    public string NumeroMatriculaIES { get; set; } = string.Empty;

    // Relacionamento 1:1 com Usuario
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    // Relacionamentos existentes
    public ICollection<MatriculaCurso> Matriculas { get; set; } = new List<MatriculaCurso>();
}