using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure.Configurations;

public class MensalidadeConfiguration : IEntityTypeConfiguration<Mensalidade>
{
    public void Configure(EntityTypeBuilder<Mensalidade> builder)
    {
        builder.ToTable("mensalidades");

        builder.HasKey(m => m.Id);

        // Relacionamento: Matrícula (1) -> Mensalidades (N)
        builder.HasOne(m => m.MatriculaCurso)
            .WithMany(mc => mc.Mensalidades)
            .HasForeignKey(m => m.MatriculaCursoId)
            .OnDelete(DeleteBehavior.Cascade); // Se apagar a matrícula, apaga as mensalidades

        builder.Property(m => m.Valor)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(m => m.Status)
            .IsRequired()
            .HasConversion<int>();
    }
}