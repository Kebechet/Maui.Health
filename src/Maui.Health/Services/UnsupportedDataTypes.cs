using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Enums.Errors;
using Kebechet.Types.Health.Models;

namespace Maui.Health.Services;

/// <summary>
/// How a read reports a data type that the device's health platform doesn't have. Touches no platform API, so the
/// tests link it as source.
/// </summary>
internal static class UnsupportedDataTypes
{
    internal static TResult ToReadResult<TResult>(HealthDataType healthDataType)
        where TResult : Result<ReadHealthDataError>, new()
    {
        return new TResult
        {
            Error = ReadHealthDataError.DataTypeNotSupported,
            ErrorException = new NotSupportedException($"The health platform of this device has no {healthDataType}."),
        };
    }
}
