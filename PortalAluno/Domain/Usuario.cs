namespace PortalAluno.Domain;

public class Usuario
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // "Aluno", "Atendente"
    public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

    // Relacionamentos (opcionais, mas ajudam na navegação)
    public Aluno? Aluno { get; set; }
    public Atendente? Atendente { get; set; }
}