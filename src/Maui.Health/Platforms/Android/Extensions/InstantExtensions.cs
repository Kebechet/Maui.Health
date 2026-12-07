namespace Maui.Health.Platforms.Android.Extensions;

internal static class InstantExtensions
{
    internal static DateTimeOffset ToDateTimeOffset(this Java.Time.Instant instant)
    {
#pragma warning disable CA1416
        var dateTime = DateTimeOffset.FromUnixTimeMilliseconds(instant.ToEpochMilli());
#pragma warning restore CA1416
        return dateTime;
    }

    internal static Java.Time.Instant ToJavaInstant(this DateTimeOffset dateTimeOffset)
    {
#pragma warning disable CA1416
        return Java.Time.Instant.OfEpochMilli(dateTimeOffset.ToUnixTimeMilliseconds())!;
#pragma warning restore CA1416
    }
}
