using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure.Configurations;

public class AtendenteConfiguration : IEntityTypeConfiguration<Atendente>
{
    public void Configure(EntityTypeBuilder<Atendente> builder)
    {
        builder.ToTable("atendentes");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Nome).IsRequired().HasMaxLength(150);
        builder.Property(a => a.MatriculaFuncional).IsRequired().HasMaxLength(20);
        builder.HasIndex(a => a.MatriculaFuncional).IsUnique();

        // Relacionamento 1:1 com Usuario
        builder.HasOne(a => a.Usuario)
            .WithOne(u => u.Atendente)
            .HasForeignKey<Atendente>(a => a.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}