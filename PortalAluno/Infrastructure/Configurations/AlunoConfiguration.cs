using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure.Configurations;

public class AlunoConfiguration : IEntityTypeConfiguration<Aluno>
{
    public void Configure(EntityTypeBuilder<Aluno> builder)
    {
        builder.ToTable("alunos");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Nome).IsRequired().HasMaxLength(150);
        builder.Property(a => a.Cpf).IsRequired().HasMaxLength(11);
        builder.HasIndex(a => a.Cpf).IsUnique();
        builder.Property(a => a.NumeroMatriculaIES).IsRequired().HasMaxLength(20);

        // Relacionamento 1:1 com Usuario
        builder.HasOne(a => a.Usuario)
            .WithOne(u => u.Aluno)
            .HasForeignKey<Aluno>(a => a.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade); // Se deletar o usuário, deleta o aluno
    }
}