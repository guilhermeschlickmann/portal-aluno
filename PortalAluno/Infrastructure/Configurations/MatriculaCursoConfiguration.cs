using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure.Configurations;

public class MatriculaCursoConfiguration : IEntityTypeConfiguration<MatriculaCurso>
{
    public void Configure(EntityTypeBuilder<MatriculaCurso> builder)
    {
        builder.ToTable("matriculas_curso");

        builder.HasKey(m => m.Id);

        // Relacionamento: Aluno (1) -> Matrículas (N)
        builder.HasOne(m => m.Aluno)
            .WithMany(a => a.Matriculas)
            .HasForeignKey(m => m.AlunoId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relacionamento: Curso (1) -> Matrículas (N)
        builder.HasOne(m => m.Curso)
            .WithMany(c => c.Matriculas)
            .HasForeignKey(m => m.CursoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(m => m.Status)
            .IsRequired()
            .HasConversion<int>(); // Salva o enum como número no banco
    }
}