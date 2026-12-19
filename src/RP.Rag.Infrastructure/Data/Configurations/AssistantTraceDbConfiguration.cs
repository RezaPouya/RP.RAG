using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RP.Rag.Domain.Entities;

internal sealed class AssistantTraceDbConfiguration : IEntityTypeConfiguration<AssistantTrace>
{
    public void Configure(EntityTypeBuilder<AssistantTrace> entity)
    {
        entity.ToTable("AssistantTraces");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.UserId).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Question).HasColumnType("text").IsRequired();
        entity.Property(x => x.Answer).HasColumnType("text");
        entity.Property(x => x.Model).HasMaxLength(200);
        entity.Property(x => x.BlockReason).HasColumnType("text");
        entity.Property(x => x.Error).HasColumnType("text");
        entity.Property(x => x.SystemPrompt).HasColumnType("text");
        entity.Property(x => x.UserPrompt).HasColumnType("text");
        entity.Property(x => x.StepsJson).HasColumnType("jsonb");
        entity.Property(x => x.ToolCallsJson).HasColumnType("jsonb");
        entity.Property(x => x.AgentTranscriptJson).HasColumnType("jsonb");
        entity.Property(x => x.GuardrailJson).HasColumnType("jsonb");
        entity.HasIndex(x => new { x.UserId, x.CreatedAt });
        entity.HasIndex(x => new { x.ConversationId, x.CreatedAt });
    }
}
