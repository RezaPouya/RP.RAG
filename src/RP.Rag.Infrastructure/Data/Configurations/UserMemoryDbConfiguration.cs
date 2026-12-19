using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RP.Rag.Domain.Entities;

internal sealed class UserMemoryDbConfiguration : IEntityTypeConfiguration<UserMemory>
{
    public void Configure(EntityTypeBuilder<UserMemory> entity)
    {
        entity.ToTable("UserMemories");
        entity.HasKey(x => x.UserId);
        entity.Property(x => x.UserId).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Summary).HasColumnType("text");
        entity.Property(x => x.CustomSummary).HasColumnType("text");
        entity.Property(x => x.CustomInstructions).HasColumnType("text");
        entity.Property(x => x.SemanticMemoryJson).HasColumnType("jsonb");
        entity.Property(x => x.EpisodicMemoryJson).HasColumnType("jsonb");
    }
}
