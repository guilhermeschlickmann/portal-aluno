using System.ComponentModel.DataAnnotations;

namespace PortalAluno.Features.Matriculas.DTOs;

public class MatriculaRequest
{
    [Required(ErrorMessage = "O ID do curso é obrigatório.")]
    public Guid CursoId { get; set; }
}