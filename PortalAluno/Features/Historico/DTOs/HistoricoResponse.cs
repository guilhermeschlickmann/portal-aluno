namespace PortalAluno.Features.Historico.DTOs;

public class HistoricoResponse
{
    public Guid MatriculaId { get; set; }
    public string NomeCurso { get; set; } = string.Empty;
    public string StatusMatricula { get; set; } = string.Empty;
    public DateTime DataMatricula { get; set; }
    public decimal ValorMensalidadeCurso { get; set; }
    public List<MensalidadeHistoricoResponse> Mensalidades { get; set; } = new();
}

public class MensalidadeHistoricoResponse
{
    public Guid Id { get; set; }
    public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public DateTime? DataPagamento { get; set; }
    public string Status { get; set; } = string.Empty;
}