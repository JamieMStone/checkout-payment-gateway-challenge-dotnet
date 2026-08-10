using Microsoft.Extensions.Logging;

using Moq;

namespace PaymentGateway.TestCommon;

public static class LoggerTestExtensions
{
    public static void VerifyLogError<T>(this Mock<ILogger<T>> mockLogger, string expectedMessageContains, Times? times = null)
    {
        mockLogger.Verify(l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(expectedMessageContains)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times ?? Times.Once());
    }

    public static void VerifyLogInformation<T>(this Mock<ILogger<T>> mockLogger, string expectedMessageContains, Times? times = null)
    {
        mockLogger.Verify(l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(expectedMessageContains)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times ?? Times.Once());
    }
}
