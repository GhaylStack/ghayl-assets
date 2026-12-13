using Finbuckle.MultiTenant.Abstractions;
using GhaylAssets.Framework.Persistence.Context;
using GhaylAssets.Framework.Shared.Multitenancy;
using GhaylAssets.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GhaylAssets.Modules.Assets.Data;

public sealed class AssetsDbContext : BaseDbContext
{
    public const string Schema = "assets";

    public AssetsDbContext(
        IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
        DbContextOptions<AssetsDbContext> options,
        IOptions<DatabaseOptions> settings,
        IHostEnvironment environment) : base(multiTenantContextAccessor, options, settings, environment) { }

    internal DbSet<Entry> Entries => Set<Entry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        var entry = modelBuilder.Entity<Entry>();
        entry.ToTable("Records");
        entry.HasKey(row => row.Id);
        entry.Property(row => row.Code).HasMaxLength(64);
        entry.Property(row => row.Version).IsConcurrencyToken();
        entry.Property(row => row.Payload).HasColumnType("jsonb");
        entry.HasIndex(row => new { row.TenantId, row.UnitId, row.Code }).IsUnique();
        entry.HasIndex(row => new { row.TenantId, row.UnitId, row.Reminder });
        entry.HasIndex(row => new { row.TenantId, row.UnitId, row.Location, row.Category });
        var movement = modelBuilder.Entity<Journal>();
        movement.ToTable("Movements");
        movement.HasKey(x => x.Id);
        movement.Property(x => x.Payload).HasColumnType("jsonb");
        movement.HasIndex(x => new { x.TenantId, x.UnitId, x.AssetId, x.Sequence }).IsUnique();
        movement.HasIndex(x => new { x.TenantId, x.UnitId, x.OperationId }).IsUnique();
        movement.HasOne<Entry>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        var scan = modelBuilder.Entity<Observation>();
        scan.ToTable("Observations");
        scan.HasKey(x => x.Id);
        scan.HasIndex(x => new { x.TenantId, x.UnitId, x.RoundId, x.AssetId }).IsUnique();
        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class Entry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid UnitId { get; init; }
    public DateOnly? Reminder { get; set; }
    public string Location { get; set; } = string.Empty;
    public string? Category { get; set; }
    public DateOnly? PlanDue { get; set; }
    public Guid? Planner { get; set; }
    public bool Retired { get; set; }
    public bool HasException { get; set; }
    public required string TenantId { get; init; }
    public required string Code { get; init; }
    public int Version { get; set; }
    public required string Payload { get; set; }
}

internal sealed class Journal
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid OperationId { get; init; }
    public required string TenantId { get; init; }
    public required Guid UnitId { get; init; }
    public required Guid AssetId { get; init; }
    public required int Sequence { get; init; }
    public required string Payload { get; init; }
}

internal sealed class Observation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string TenantId { get; init; }
    public required Guid UnitId { get; init; }
    public required Guid AssetId { get; init; }
    public required Guid RoundId { get; init; }
    public required Guid Actor { get; init; }
    public required DateTimeOffset At { get; init; }
    public required string Location { get; init; }
}
