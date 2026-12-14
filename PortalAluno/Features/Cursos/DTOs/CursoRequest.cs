using System.ComponentModel.DataAnnotations;

namespace PortalAluno.Features.Cursos.DTOs;

public class CursoRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Descricao { get; set; } = string.Empty;

    [Required(ErrorMessage = "A carga horária é obrigatória.")]
    [Range(1, 10000, ErrorMessage = "A carga horária deve ser entre 1 e 10000 horas.")]
    public int CargaHoraria { get; set; }

    [Required(ErrorMessage = "O valor da mensalidade é obrigatório.")]
    [Range(0.01, 10000.00, ErrorMessage = "O valor deve ser maior que zero.")]
    public decimal ValorMensalidade { get; set; }
}