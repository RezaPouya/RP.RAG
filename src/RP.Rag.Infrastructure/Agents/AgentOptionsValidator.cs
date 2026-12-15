using Microsoft.Extensions.Options;
using RP.Rag.Infrastructure.Agents.Providers.OpenAiCompatible;

namespace RP.Rag.Infrastructure.Agents;

public sealed class AgentOptionsValidator(IOptions<OpenAiCompatibleOptions> providerOptions)
    : IValidateOptions<AgentOptions>
{
    public ValidateOptionsResult Validate(string? name, AgentOptions options)
    {
        if (options.MaxRounds is < 1 or > 10)
            return ValidateOptionsResult.Fail("Agent:MaxRounds must be between 1 and 10.");
        if (options.MaxToolCalls is < 1 or > 30)
            return ValidateOptionsResult.Fail("Agent:MaxToolCalls must be between 1 and 30.");
        if (options.MaxExecutionSeconds is < 5 or > 300)
            return ValidateOptionsResult.Fail("Agent:MaxExecutionSeconds must be between 5 and 300.");
        if (options.MaxToolResultCharacters is < 1000 or > 50000)
            return ValidateOptionsResult.Fail("Agent:MaxToolResultCharacters must be between 1000 and 50000.");

        if (options.Enabled)
        {
            var provider = providerOptions.Value;
            if (!Uri.TryCreate(provider.BaseUrl, UriKind.Absolute, out _))
                return ValidateOptionsResult.Fail("Agent is enabled but OpenAiCompatible:BaseUrl is not a valid absolute URL.");
            if (string.IsNullOrWhiteSpace(provider.Model))
                return ValidateOptionsResult.Fail("Agent is enabled but OpenAiCompatible:Model is empty.");
        }

        return ValidateOptionsResult.Success;
    }
}
