namespace PortalAluno.Features.Cursos.DTOs;

public class CursoResponse
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public int CargaHoraria { get; set; }
    public decimal ValorMensalidade { get; set; }
}