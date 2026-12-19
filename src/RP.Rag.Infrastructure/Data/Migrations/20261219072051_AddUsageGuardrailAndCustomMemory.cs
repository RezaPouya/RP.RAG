using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RP.Rag.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUsageGuardrailAndCustomMemory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomInstructions",
                table: "UserMemories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomSummary",
                table: "UserMemories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CompletionTokens",
                table: "Conversations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "PromptTokens",
                table: "Conversations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "TotalTokens",
                table: "Conversations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "CompletionTokens",
                table: "AssistantTraces",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "GuardrailJson",
                table: "AssistantTraces",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PromptTokens",
                table: "AssistantTraces",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TotalTokens",
                table: "AssistantTraces",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomInstructions",
                table: "UserMemories");

            migrationBuilder.DropColumn(
                name: "CustomSummary",
                table: "UserMemories");

            migrationBuilder.DropColumn(
                name: "CompletionTokens",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "PromptTokens",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "TotalTokens",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "CompletionTokens",
                table: "AssistantTraces");

            migrationBuilder.DropColumn(
                name: "GuardrailJson",
                table: "AssistantTraces");

            migrationBuilder.DropColumn(
                name: "PromptTokens",
                table: "AssistantTraces");

            migrationBuilder.DropColumn(
                name: "TotalTokens",
                table: "AssistantTraces");
        }
    }
}
