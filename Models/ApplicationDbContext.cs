using Microsoft.EntityFrameworkCore;

namespace Parqueadero.Models;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Empresa> Empresas { get; set; }
    public DbSet<Parqueadero> Parqueaderos { get; set; }
    public DbSet<Piso> Pisos { get; set; }
    public DbSet<Zona> Zonas { get; set; }
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Tarifa> Tarifas { get; set; }
    public DbSet<Vehiculo> Vehiculos { get; set; }
    public DbSet<Reserva> Reservas { get; set; }
    public DbSet<Descuento> Descuentos { get; set; }
    public DbSet<Cobro> Cobros { get; set; }
    public DbSet<Recibo> Recibos { get; set; }
    public DbSet<PlanEspecial> PlanesEspeciales { get; set; }
    public DbSet<OcrJob> OcrJobs { get; set; }
    public DbSet<FilteredImage> FilteredImages { get; set; }
    public DbSet<EmailLog> EmailLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ===== RELATIONSHIPS =====

        // Empresa -> Parqueaderos (1:M)
        modelBuilder.Entity<Empresa>()
            .HasMany(e => e.Parqueaderos)
            .WithOne(p => p.Empresa)
            .HasForeignKey(p => p.EmpresaId)
            .OnDelete(DeleteBehavior.Cascade);

        // Parqueadero -> Pisos (1:M)
        modelBuilder.Entity<Parqueadero>()
            .HasMany(p => p.Pisos)
            .WithOne(pi => pi.Parqueadero)
            .HasForeignKey(pi => pi.ParqueaderoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Piso -> Zonas (1:M)
        modelBuilder.Entity<Piso>()
            .HasMany(pi => pi.Zonas)
            .WithOne(z => z.Piso)
            .HasForeignKey(z => z.PisoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Usuario -> Empresa (M:1, optional)
        modelBuilder.Entity<Usuario>()
            .HasOne(u => u.Empresa)
            .WithMany()
            .HasForeignKey(u => u.EmpresaId)
            .OnDelete(DeleteBehavior.SetNull);

        // Usuario -> PlanEspecial (M:1, optional)
        modelBuilder.Entity<Usuario>()
            .HasOne(u => u.PlanEspecial)
            .WithMany()
            .HasForeignKey(u => u.PlanEspecialId)
            .OnDelete(DeleteBehavior.SetNull);

        // Vehiculo -> Usuario (M:1)
        modelBuilder.Entity<Vehiculo>()
            .HasOne(v => v.Usuario)
            .WithMany()
            .HasForeignKey(v => v.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        // Reserva -> Zona (M:1)
        modelBuilder.Entity<Reserva>()
            .HasOne(r => r.Zona)
            .WithMany()
            .HasForeignKey(r => r.ZonaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Reserva -> Usuario (M:1)
        modelBuilder.Entity<Reserva>()
            .HasOne(r => r.Usuario)
            .WithMany()
            .HasForeignKey(r => r.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        // Reserva -> Vehiculo (M:1)
        modelBuilder.Entity<Reserva>()
            .HasOne(r => r.Vehiculo)
            .WithMany()
            .HasForeignKey(r => r.VehiculoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tarifa -> Parqueadero (M:1)
        modelBuilder.Entity<Tarifa>()
            .HasOne<Parqueadero>()
            .WithMany(p => p.Tarifas)
            .HasForeignKey(t => t.ParqueaderoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Cobro -> Reserva (M:1)
        modelBuilder.Entity<Cobro>()
            .HasOne(c => c.Reserva)
            .WithMany()
            .HasForeignKey(c => c.ReservaId)
            .OnDelete(DeleteBehavior.Cascade);

        // Cobro -> Tarifa (M:1)
        modelBuilder.Entity<Cobro>()
            .HasOne(c => c.Tarifa)
            .WithMany()
            .HasForeignKey(c => c.TarifaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Cobro -> Descuento (M:1, optional)
        modelBuilder.Entity<Cobro>()
            .HasOne(c => c.Descuento)
            .WithMany()
            .HasForeignKey(c => c.DescuentoId)
            .OnDelete(DeleteBehavior.SetNull);

        // Recibo -> Cobro (1:1)
        modelBuilder.Entity<Recibo>()
            .HasOne(r => r.Cobro)
            .WithMany()
            .OnDelete(DeleteBehavior.Cascade);

        // OcrJob -> Reserva (M:1)
        modelBuilder.Entity<OcrJob>()
            .HasOne(o => o.Reserva)
            .WithMany()
            .HasForeignKey(o => o.ReservaId)
            .OnDelete(DeleteBehavior.Cascade);

        // FilteredImage -> OcrJob (M:1)
        modelBuilder.Entity<FilteredImage>()
            .HasOne(fi => fi.OcrJob)
            .WithMany()
            .HasForeignKey(fi => fi.OcrJobId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index for OcrJob queries
        modelBuilder.Entity<OcrJob>()
            .HasIndex(o => o.Estado);

        modelBuilder.Entity<OcrJob>()
            .HasIndex(o => o.ReservaId);

        // Index for FilteredImage queries
        modelBuilder.Entity<FilteredImage>()
            .HasIndex(fi => fi.OcrJobId);

        modelBuilder.Entity<FilteredImage>()
            .HasIndex(fi => fi.FilterType);

        // ===== COLUMN PRECISION =====

        // Parqueadero lat/long: decimal(9,6) for ~1.1m accuracy
        modelBuilder.Entity<Parqueadero>()
            .Property(p => p.Latitud)
            .HasColumnType("decimal(9,6)");
        modelBuilder.Entity<Parqueadero>()
            .Property(p => p.Longitud)
            .HasColumnType("decimal(9,6)");

        // ===== INDEXES =====

        // Foreign key indexes for query performance
        modelBuilder.Entity<Parqueadero>()
            .HasIndex(p => p.EmpresaId);

        modelBuilder.Entity<Piso>()
            .HasIndex(pi => pi.ParqueaderoId);

        modelBuilder.Entity<Zona>()
            .HasIndex(z => z.PisoId);

        modelBuilder.Entity<Vehiculo>()
            .HasIndex(v => v.Placa)
            .IsUnique();

        modelBuilder.Entity<Vehiculo>()
            .HasIndex(v => v.UsuarioId);

        modelBuilder.Entity<Reserva>()
            .HasIndex(r => r.ZonaId);

        modelBuilder.Entity<Reserva>()
            .HasIndex(r => r.UsuarioId);

        modelBuilder.Entity<Reserva>()
            .HasIndex(r => r.VehiculoId);

        modelBuilder.Entity<Reserva>()
            .HasIndex(r => new { r.VehiculoId, r.Estado })
            .HasDatabaseName("IX_Reserva_VehiculoId_Estado");

        modelBuilder.Entity<Tarifa>()
            .HasIndex(t => t.ParqueaderoId);

        modelBuilder.Entity<Cobro>()
            .HasIndex(c => c.ReservaId);

        modelBuilder.Entity<Cobro>()
            .HasIndex(c => c.TarifaId);

        modelBuilder.Entity<Cobro>()
            .HasIndex(c => c.DescuentoId);

        // ===== SEED DATA =====

        modelBuilder.Entity<Usuario>().HasData(
            new Usuario
            {
                Id = 1,
                Nombre = "Super Usuario",
                Correo = "superadmin@gmail.com",
                Rol = Rol.SuperUsuario,
                Clave = "$2a$11$Fu8vYpe9qhadk.b8B/Az7enrXNKEa93JHXNyIWLo2N205GRInyw4C"
            }
        );
    }
}