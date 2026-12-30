using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Enums.Errors;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Maui.Health.Services;
using Xunit;

namespace Maui.Health.Tests;

public class UnsupportedDataTypesTests
{
    /// <summary>
    /// An empty success would read as "the user has no sessions".
    /// </summary>
    [Fact]
    public void ToReadResult_Always_FailsWithATypedErrorThatNamesTheType()
    {
        // Act
        var readResult = UnsupportedDataTypes.ToReadResult<HealthDataReadResult<MindfulnessSessionDto>>(HealthDataType.MindfulnessSession);

        // Assert
        Assert.True(readResult.IsError);
        Assert.Equal(ReadHealthDataError.DataTypeNotSupported, readResult.Error);
        Assert.IsType<NotSupportedException>(readResult.ErrorException);
        Assert.Contains(nameof(HealthDataType.MindfulnessSession), readResult.ErrorException.Message);
        Assert.Empty(readResult.Records);
    }
}
