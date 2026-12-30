using Foundation;
using HealthKit;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;

namespace Maui.Health.Platforms.iOS.Extensions;

/// <summary>
/// Conversions for the types that HealthKit stores as a time and one of a few values, instead of a number.
/// </summary>
internal static class HKCategorySampleExtensions
{
    public static TDto? ToDto<TDto>(this HKCategorySample sample)
        where TDto : HealthMetricBase
    {
        return typeof(TDto).Name switch
        {
            nameof(MindfulnessSessionDto) => sample.ToMindfulnessSessionDto() as TDto,
            _ => null
        };
    }

    public static MindfulnessSessionDto ToMindfulnessSessionDto(this HKCategorySample sample)
    {
        var startTime = sample.ToRecordingDateTimeOffset(sample.StartDate);
        var endTime = sample.ToRecordingDateTimeOffset(sample.EndDate);

        return new MindfulnessSessionDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = HKQuantitySampleExtensions.CreateDeviceDetail(sample.Device),
            Timestamp = startTime,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    public static HKCategorySample ToHKCategorySample(this MindfulnessSessionWriteData dto, NSDictionary metadata)
    {
        return HKCategorySample.FromType(
            HKCategoryType.Create(HKCategoryTypeIdentifier.MindfulSession)!,
            (nint)(long)HKCategoryValue.NotApplicable,
            dto.StartTime.ToNSDate(),
            dto.EndTime.ToNSDate(),
            metadata);
    }
}
