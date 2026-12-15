using System.Text.Json;
using System.Text.Json.Serialization;

namespace RP.Rag.Infrastructure.Agents.Providers.OpenAiCompatible;

internal static class OpenAiCompatibleJson
{
    internal static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
