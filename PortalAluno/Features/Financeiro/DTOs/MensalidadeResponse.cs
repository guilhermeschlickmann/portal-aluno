namespace PortalAluno.Features.Financeiro.DTOs;

public class MensalidadeResponse
{
    public Guid Id { get; set; }
    public Guid MatriculaId { get; set; }
    public string NomeCurso { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public DateTime? DataPagamento { get; set; }
    public string Status { get; set; } = string.Empty;
}