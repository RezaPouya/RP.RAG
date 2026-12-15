using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RP.Rag.Domain.Entities.Shopping;

namespace RP.Rag.Infrastructure.Data.Configurations;

internal sealed class ShoppingCartDbConfiguration : IEntityTypeConfiguration<ShoppingCart>
{
    public void Configure(EntityTypeBuilder<ShoppingCart> entity)
    {
        entity.ToTable("ShoppingCarts");
        entity.HasKey(x => x.Id);

        entity.Property(x => x.UserId)
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();

        // One persistent cart per authenticated user.
        entity.HasIndex(x => x.UserId).IsUnique();
    }
}


