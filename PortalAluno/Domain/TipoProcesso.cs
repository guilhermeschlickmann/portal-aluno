namespace PortalAluno.Domain;

public class TipoProcesso
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public bool RequerDocumento { get; set; }
}