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
        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class Entry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid UnitId { get; init; }
    public DateOnly? Reminder { get; set; }
    public bool HasException { get; set; }
    public required string TenantId { get; init; }
    public required string Code { get; init; }
    public int Version { get; set; }
    public required string Payload { get; set; }
}
