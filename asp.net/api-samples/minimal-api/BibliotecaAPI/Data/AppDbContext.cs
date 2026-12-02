using BibliotecaAPI.Model;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Utente> Utenti { get; set; } = null!;
    public DbSet<Prestito> Prestiti { get; set; } = null!;
    public DbSet<Libro> Libri { get; set; } = null!;
    public DbSet<PrestitoLibro> PrestitiLibri { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Avendo definito le skip navigation properties tra Prestito e Libro,
        // occorre istruire EF Core affinché la relazione molti a molti passi attraverso PrestitoLibro.
        modelBuilder.Entity<Prestito>()
            .HasMany(p => p.Libri)
            .WithMany(l => l.Prestiti)
            .UsingEntity<PrestitoLibro>();
    }
}
