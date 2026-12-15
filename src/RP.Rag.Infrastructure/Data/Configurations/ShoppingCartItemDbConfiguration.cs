using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RP.Rag.Domain.Entities.Shopping;

namespace RP.Rag.Infrastructure.Data.Configurations;

internal sealed class ShoppingCartItemDbConfiguration : IEntityTypeConfiguration<ShoppingCartItem>
{
    public void Configure(EntityTypeBuilder<ShoppingCartItem> entity)
    {
        entity.ToTable("ShoppingCartItems", table =>
            table.HasCheckConstraint("CK_ShoppingCartItems_Quantity_Positive", "\"Quantity\" > 0"));

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Quantity).IsRequired();
        entity.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();

        entity.HasOne(x => x.ShoppingCart)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.ShoppingCartId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(x => new { x.ShoppingCartId, x.ProductId }).IsUnique();
        entity.HasIndex(x => x.ProductId);
    }
}


