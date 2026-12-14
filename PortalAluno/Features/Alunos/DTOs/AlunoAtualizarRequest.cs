using System.ComponentModel.DataAnnotations;

namespace PortalAluno.Features.Alunos.DTOs;

public class AlunoAtualizarRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "A data de nascimento é obrigatória.")]
    public DateTime DataNascimento { get; set; }
}