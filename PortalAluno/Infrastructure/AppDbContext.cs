using Microsoft.EntityFrameworkCore;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Novos DbSets
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Aluno> Alunos { get; set; }
    public DbSet<Atendente> Atendentes { get; set; }

    // DbSets Antigos (Continuam)
    public DbSet<Curso> Cursos { get; set; }
    public DbSet<MatriculaCurso> Matriculas { get; set; }
    public DbSet<Mensalidade> Mensalidades { get; set; }

    public DbSet<TipoProcesso> TiposProcesso { get; set; }
    public DbSet<ProcessoAluno> ProcessosAluno { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}