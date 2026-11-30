using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Domain.Common;
using RouteMind.Domain.Modules.Fleet;
using RouteMind.Domain.Modules.Orders;
using RouteMind.Domain.Modules.Routing;
using RouteMind.Domain.Modules.Tenancy;
using DomainCoordinates = RouteMind.Domain.ValueObjects.Coordinates;

namespace RouteMind.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentTenantService _currentTenantService;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentTenantService currentTenantService)
        : base(options)
    {
        _currentTenantService = currentTenantService;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantUser> Users => Set<TenantUser>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<DeliveryOrder> Orders => Set<DeliveryOrder>();
    public DbSet<RoutePlan> RoutePlans => Set<RoutePlan>();
    public DbSet<RouteStop> RouteStops => Set<RouteStop>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Habilitar extensión PostGIS en PostgreSQL
        modelBuilder.HasPostgresExtension("postgis");

        // Conversor de Valor para transformar Coordinates (Dominio puro) <-> Point (PostGIS SRID 4326)
        var geometryFactory = new GeometryFactory(new PrecisionModel(), 4326);

        // Configuración de DeliveryOrder
        modelBuilder.Entity<DeliveryOrder>(builder =>
        {
            builder.HasKey(o => o.Id);
            builder.Property(o => o.OrderCode).HasMaxLength(50).IsRequired();
            builder.Property(o => o.CustomerName).HasMaxLength(150).IsRequired();
            builder.Property(o => o.CustomerPhone).HasMaxLength(30);
            builder.Property(o => o.DeliveryAddress).HasMaxLength(300).IsRequired();

            // Mapeo espacial de coordenadas a columna PostGIS Geometry(Point, 4326)
            builder.Property(o => o.Location)
                .HasConversion(
                    c => geometryFactory.CreatePoint(new Coordinate(c.Longitude, c.Latitude)),
                    p => new DomainCoordinates(p.Y, p.X)
                )
                .HasColumnType("geometry(Point, 4326)")
                .IsRequired();

            builder.HasIndex(o => o.TenantId);
            builder.HasIndex(o => new { o.TenantId, o.OrderCode }).IsUnique();
        });

        // Configuración de RouteStop
        modelBuilder.Entity<RouteStop>(builder =>
        {
            builder.HasKey(s => s.Id);
            builder.Property(s => s.Location)
                .HasConversion(
                    c => geometryFactory.CreatePoint(new Coordinate(c.Longitude, c.Latitude)),
                    p => new DomainCoordinates(p.Y, p.X)
                )
                .HasColumnType("geometry(Point, 4326)")
                .IsRequired();

            builder.OwnsOne(s => s.Proof, proof =>
            {
                proof.Property(p => p.SignatureUrl).HasMaxLength(500);
                proof.Property(p => p.PhotoUrl).HasMaxLength(500);
                proof.Property(p => p.Notes).HasMaxLength(1000);
            });

            builder.HasIndex(s => s.RoutePlanId);
            builder.HasIndex(s => s.TenantId);
        });

        // Configuración de Tenant
        modelBuilder.Entity<Tenant>(builder =>
        {
            builder.HasKey(t => t.Id);
            builder.Property(t => t.Name).HasMaxLength(150).IsRequired();
            builder.Property(t => t.Slug).HasMaxLength(60).IsRequired();
            builder.Property(t => t.TaxId).HasMaxLength(30).IsRequired();
            builder.Property(t => t.ContactEmail).HasMaxLength(200);
            builder.HasIndex(t => t.Slug).IsUnique();
            builder.HasIndex(t => t.TaxId).IsUnique();
        });

        // Configuración de TenantUser
        modelBuilder.Entity<TenantUser>(builder =>
        {
            builder.HasKey(u => u.Id);
            builder.Property(u => u.Email).HasMaxLength(200).IsRequired();
            builder.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            builder.HasIndex(u => u.Email).IsUnique();
            builder.HasIndex(u => u.TenantId);
        });

        // Configuración de Vehicle
        modelBuilder.Entity<Vehicle>(builder =>
        {
            builder.HasKey(v => v.Id);
            builder.Property(v => v.PlateNumber).HasMaxLength(20).IsRequired();
            builder.Property(v => v.Model).HasMaxLength(100);
            builder.HasIndex(v => new { v.TenantId, v.PlateNumber }).IsUnique();
        });

        // Configuración de Driver
        modelBuilder.Entity<Driver>(builder =>
        {
            builder.HasKey(d => d.Id);
            builder.Property(d => d.FirstName).HasMaxLength(100).IsRequired();
            builder.Property(d => d.LastName).HasMaxLength(100).IsRequired();
            builder.Property(d => d.LicenseNumber).HasMaxLength(50);
            builder.Property(d => d.Phone).HasMaxLength(30);
            builder.HasIndex(d => d.TenantId);
        });

        // Configuración de RoutePlan
        modelBuilder.Entity<RoutePlan>(builder =>
        {
            builder.HasKey(r => r.Id);
            builder.Property(r => r.Name).HasMaxLength(150).IsRequired();
            builder.HasMany(r => r.Stops).WithOne().HasForeignKey(s => s.RoutePlanId);
            builder.HasIndex(r => r.TenantId);
        });

        // Aplicar Filtro Global Multi-Inquilino (Multi-Tenancy)
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IMultiTenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(ApplicationDbContext)
                    .GetMethod(nameof(ConfigureGlobalTenantFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?
                    .MakeGenericMethod(entityType.ClrType);

                method?.Invoke(null, new object[] { modelBuilder, this });
            }
        }
    }

    private static void ConfigureGlobalTenantFilter<TEntity>(ModelBuilder modelBuilder, ApplicationDbContext context)
        where TEntity : class, IMultiTenantEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            context._currentTenantService.TenantId == null || e.TenantId == context._currentTenantService.TenantId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var currentTenantId = _currentTenantService.TenantId;

        foreach (var entry in ChangeTracker.Entries<IMultiTenantEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty && currentTenantId.HasValue)
            {
                entry.Entity.TenantId = currentTenantId.Value;
            }
        }

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.MarkAsUpdated();
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
