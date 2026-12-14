namespace PortalAluno.Domain;

public class Curso
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public int CargaHoraria { get; set; }
    public decimal ValorMensalidade { get; set; }

    // Propriedade de navegação: um curso tem várias matrículas
    public ICollection<MatriculaCurso> Matriculas { get; set; } = new List<MatriculaCurso>();
}