using System.Runtime.Versioning;
using Foundation;
using HealthKit;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;

namespace Maui.Health.Platforms.iOS.Extensions;

/// <summary>
/// The enums of the DTOs have HealthKit's numbers, so a value of a later iOS stays what it is.
/// </summary>
[SupportedOSPlatform("ios18.0")]
internal static class HKStateOfMindExtensions
{
    public static StateOfMindDto ToStateOfMindDto(this HKStateOfMind sample)
    {
        return new StateOfMindDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = HKQuantitySampleExtensions.CreateDeviceDetail(sample.Device),
            Timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate),
            Kind = (StateOfMindKind)(long)sample.Kind,
            Valence = sample.Valence,
            Labels = [.. sample.Labels.Select(x => (StateOfMindLabel)(long)x)],
            Associations = [.. sample.Associations.Select(x => (StateOfMindAssociation)(long)x)]
        };
    }

    public static HKStateOfMind ToHKStateOfMind(this StateOfMindWriteData dto, NSMutableDictionary<NSString, NSObject> metadata)
    {
        return HKStateOfMind.Create(
            dto.Timestamp.ToNSDate(),
            (HKStateOfMindKind)(long)dto.Kind,
            dto.Valence,
            [.. dto.Labels.Select(x => (HKStateOfMindLabel)(long)x)],
            [.. dto.Associations.Select(x => (HKStateOfMindAssociation)(long)x)],
            new NSDictionary<NSString, NSObject>(metadata.Keys, metadata.Values));
    }
}
