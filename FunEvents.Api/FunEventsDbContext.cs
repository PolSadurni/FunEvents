using FunEvents.Api.Datos;
using Microsoft.EntityFrameworkCore;

public class FunEventsDbContext(DbContextOptions<FunEventsDbContext> options) : DbContext(options)
{
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Reserva> Reservas => Set<Reserva>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Evento>().HasKey(e => e.Codigo);
        modelBuilder.Entity<Usuario>().HasKey(e => e.Codigo);

        modelBuilder.Entity<Reserva>(r =>
        {
            r.HasOne<Evento>().WithMany().HasForeignKey(x => x.CodigoEvento);
            r.HasOne<Usuario>().WithMany().HasForeignKey(x => x.CodigoUsuario);
            r.HasIndex(x => x.ClaveIdempotencia).IsUnique();
        });
    }
}