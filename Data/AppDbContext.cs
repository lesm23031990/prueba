using Microsoft.EntityFrameworkCore;
using SecureAuth.Models;

namespace SecureAuth.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuarios");
            entity.HasIndex(u => u.Dni).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Dni).HasMaxLength(8);
            entity.Property(u => u.Email).HasMaxLength(256);
            entity.Property(u => u.PasswordHash).HasMaxLength(512);
            entity.Property(u => u.Nombre).HasMaxLength(100);
        });


    }
}
