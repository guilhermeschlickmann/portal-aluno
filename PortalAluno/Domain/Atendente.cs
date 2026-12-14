namespace PortalAluno.Domain;

public class Atendente
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string MatriculaFuncional { get; set; } = string.Empty;

    // Relacionamento 1:1 com Usuario
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
}