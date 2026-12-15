using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RP.Rag.Domain.Entities.Shopping;

namespace RP.Rag.Infrastructure.Data.Configurations;

internal sealed class ProductBookmarkDbConfiguration : IEntityTypeConfiguration<ProductBookmark>
{
    public void Configure(EntityTypeBuilder<ProductBookmark> entity)
    {
        entity.ToTable("ProductBookmarks");
        entity.HasKey(x => x.Id);

        entity.Property(x => x.UserId)
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(x => x.CreatedAt).IsRequired();

        entity.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // A user can bookmark a product only once.
        entity.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();

        // Supports listing a user's bookmarks by creation date.
        entity.HasIndex(x => new { x.UserId, x.CreatedAt });
    }
}


