namespace PortalAluno.Domain;

public enum StatusMensalidade
{
    Pendente = 1,
    Pago = 2,
    Atrasado = 3,
    Cancelado = 4
}

public class Mensalidade
{
    public Guid Id { get; set; }

    public Guid MatriculaCursoId { get; set; }
    public MatriculaCurso MatriculaCurso { get; set; } = null!;

    public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public DateTime? DataPagamento { get; set; } // O '?' significa que pode ser nulo (ainda não pago)

    public StatusMensalidade Status { get; set; } = StatusMensalidade.Pendente;
}