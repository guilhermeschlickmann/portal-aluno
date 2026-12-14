namespace PortalAluno.Domain;

public enum StatusProcesso
{
    Pendente = 1,
    EmAnalise = 2,
    Deferido = 3,
    Indeferido = 4,
    Cancelado = 5
}

public class ProcessoAluno
{
    public Guid Id { get; set; }
    public string? TicketCode { get; set; }

    public Guid AlunoId { get; set; }
    public Aluno Aluno { get; set; } = null!;

    public Guid TipoProcessoId { get; set; }
    public TipoProcesso TipoProcesso { get; set; } = null!;

    public string Descricao { get; set; } = string.Empty;
    public string? UrlDocumento { get; set; } 
    public string? DadosFormularioJson { get; set; }

    public StatusProcesso Status { get; set; } = StatusProcesso.Pendente;
    public DateTime DataAbertura { get; set; } = DateTime.UtcNow;

    public DateTime? DataResposta { get; set; }
    public string? ParecerAtendente { get; set; }
    public Guid? AtendenteId { get; set; }
    public Atendente? Atendente { get; set; }
}