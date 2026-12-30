using HealthKit;
using Kebechet.Types.Health.Models.Metrics;

namespace Maui.Health.Platforms.iOS.Extensions;

internal static class HKSampleExtensions
{
    /// <param name="sample">The sample to convert</param>
    /// <param name="healthStore">The store to read the values from, for a DTO that lists every value of the sample</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The DTO, or null for a sample that is no <typeparamref name="TDto"/></returns>
    public static async Task<TDto?> ToDto<TDto>(this HKSample sample, HKHealthStore healthStore, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        var categorySample = sample as HKCategorySample;
        if (categorySample is not null)
        {
            return categorySample.ToDto<TDto>();
        }

        var quantitySample = sample as HKQuantitySample;
        if (quantitySample is not null)
        {
            return await quantitySample.ToDto<TDto>(healthStore, cancellationToken);
        }

        if (OperatingSystem.IsIOSVersionAtLeast(18))
        {
            var stateOfMind = sample as HKStateOfMind;
            if (stateOfMind is not null)
            {
                return stateOfMind.ToStateOfMindDto() as TDto;
            }
        }

        return null;
    }
}
