using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure.Configurations;

public class CursoConfiguration : IEntityTypeConfiguration<Curso>
{
    public void Configure(EntityTypeBuilder<Curso> builder)
    {
        builder.ToTable("cursos");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Nome)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.Descricao)
            .HasMaxLength(500);

        builder.Property(c => c.ValorMensalidade)
            .IsRequired()
            .HasColumnType("decimal(18,2)"); // 18 dígitos no total, 2 casas decimais
    }
}