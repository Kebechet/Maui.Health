using Foundation;
using HealthKit;

namespace Maui.Health.Platforms.iOS.Helpers;

/// <summary>
/// One value of a quantity sample. A sample holds one or, as a series, many.
/// </summary>
internal sealed record HKQuantityValue(NSDate Date, HKQuantity Quantity);
