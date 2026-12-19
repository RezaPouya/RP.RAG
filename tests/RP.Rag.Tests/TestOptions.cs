using Microsoft.Extensions.Options;
using Moq;

namespace RP.Rag.Tests;

internal static class TestOptions
{
    public static IOptionsMonitor<T> Monitor<T>(T value) where T : class
    {
        var mock = new Mock<IOptionsMonitor<T>>();
        mock.SetupGet(x => x.CurrentValue).Returns(value);
        return mock.Object;
    }
}
