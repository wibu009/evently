using Evently.Modules.Organizations.Domain.BlockedIdentities;
using Evently.Modules.Organizations.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Organizations.Infrastructure.BlockedIdentities;

internal sealed class BlockedIdentityConfiguration : IEntityTypeConfiguration<BlockedIdentity>
{
    public void Configure(EntityTypeBuilder<BlockedIdentity> builder)
    {
        builder.ToTable("blocked_identities");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.ValueHash).HasMaxLength(64);
        builder.Property(b => b.MaskedHint).HasMaxLength(64);
        builder.Property(b => b.Reason).HasMaxLength(300);

        builder.HasIndex(b => new { b.Kind, b.ValueHash, b.IsActive });
    }
}

internal sealed class BlockedIdentityRepository(OrganizationsDbContext context) : IBlockedIdentityRepository
{
    public Task<BlockedIdentity?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.BlockedIdentities.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<bool> IsBlockedAsync(BlockedIdentityKind kind, string rawValue, CancellationToken cancellationToken = default)
    {
        string hash = BlockedIdentity.ComputeHash(kind, rawValue);
        return context.BlockedIdentities.AnyAsync(
            b => b.IsActive && b.Kind == kind && b.ValueHash == hash,
            cancellationToken);
    }

    public void Insert(BlockedIdentity identity) => context.BlockedIdentities.Add(identity);
}
