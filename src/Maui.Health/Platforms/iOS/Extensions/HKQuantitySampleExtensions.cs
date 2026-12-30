using System.Runtime.Versioning;
using Foundation;
using HealthKit;
using Kebechet.Types.Health.Constants;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Maui.Health.Platforms.iOS.Helpers;
using UnitsNet;

namespace Maui.Health.Platforms.iOS.Extensions;

internal static class HKQuantitySampleExtensions
{
    private static HKUnit _beatsPerMinute => HKUnit.Count.UnitDividedBy(HKUnit.Minute);
    private static HKUnit _millisecond => HKUnit.FromString("ms");

    /// <param name="sample">The sample to convert</param>
    /// <param name="healthStore">The store to read the values from, for a DTO that lists every value of the sample</param>
    /// <param name="cancellationToken">Cancellation token</param>
    public static async Task<TDto?> ToDto<TDto>(this HKQuantitySample sample, HKHealthStore healthStore, CancellationToken cancellationToken)
        where TDto : HealthMetricBase
    {
        if (typeof(TDto) == typeof(HeartRateDto))
        {
            var values = await healthStore.ReadValues(sample, cancellationToken);
            return sample.ToHeartRateDto(values) as TDto;
        }

        return typeof(TDto).Name switch
        {
            nameof(StepsDto) => sample.ToStepsDto() as TDto,
            nameof(WeightDto) => sample.ToWeightDto() as TDto,
            nameof(HeightDto) => sample.ToHeightDto() as TDto,
            nameof(ActiveCaloriesBurnedDto) => sample.ToActiveCaloriesBurnedDto() as TDto,
            nameof(BodyFatDto) => sample.ToBodyFatDto() as TDto,
            nameof(Vo2MaxDto) => sample.ToVo2MaxDto() as TDto,
            nameof(RestingHeartRateDto) => sample.ToRestingHeartRateDto() as TDto,
            nameof(HeartRateVariabilitySdnnDto) => sample.ToHeartRateVariabilitySdnnDto() as TDto,
            nameof(WorkoutEffortDto) when OperatingSystem.IsIOSVersionAtLeast(18) => sample.ToWorkoutEffortDto() as TDto,
            nameof(OxygenSaturationDto) => sample.ToOxygenSaturationDto() as TDto,
            nameof(HydrationDto) => sample.ToHydrationDto() as TDto,
            _ => null
        };
    }

    internal static DeviceDetail? CreateDeviceDetail(HKDevice? sampleDevice)
    {
        if (sampleDevice is null)
        {
            return null;
        }

        return new DeviceDetail
        {
            Name = sampleDevice.Name,
            Manufacturer = sampleDevice.Manufacturer,
            Model = sampleDevice.Model,
            Id = sampleDevice.UdiDeviceIdentifier,
            HardwareVersion = sampleDevice.HardwareVersion,
            SoftwareVersion = sampleDevice.SoftwareVersion
        };
    }

    /// <summary>
    /// Metadata for a brand-new sample — a fresh sync identifier plus version 1.
    /// </summary>
    /// <remarks>
    /// Stamping every new sample with a sync identifier is what enables atomic in-place update later:
    /// a subsequent <c>SaveObjects</c> call that reuses the same <c>HKMetadataKeySyncIdentifier</c> with
    /// a higher <c>HKMetadataKeySyncVersion</c> tells HealthKit to replace the previous sample without
    /// a delete-then-insert window.
    /// </remarks>
    public static NSMutableDictionary<NSString, NSObject> CreateSyncMetadata()
        => CreateSyncMetadata(Guid.NewGuid().ToString(), syncVersion: 1);

    /// <summary>
    /// Metadata that binds a sample to an existing sync identifier at the supplied version.
    /// The update path uses this to emit a replacement sample that HealthKit atomically swaps in.
    /// </summary>
    public static NSMutableDictionary<NSString, NSObject> CreateSyncMetadata(string syncId, int syncVersion)
        => new()
        {
            [HKMetadataKey.SyncIdentifier] = new NSString(syncId),
            [HKMetadataKey.SyncVersion] = NSNumber.FromInt32(syncVersion),
        };

    /// <summary>
    /// Wall-clock <see cref="DateTimeOffset"/> for <paramref name="moment"/> in the sample's
    /// recording zone (<c>HKMetadataKeyTimeZone</c>). When the metadata is absent — typical for
    /// older samples or writers that didn't stamp it — the offset falls back to UTC.
    /// <see cref="NSTimeZone.SecondsFromGMT(NSDate)"/> is queried per-moment so DST transitions
    /// inside an interval sample are honoured on the start and end independently.
    /// </summary>
    internal static DateTimeOffset ToRecordingDateTimeOffset(this HKSample sample, NSDate moment)
    {
        var utcInstant = moment.ToDateTimeOffset();
        var timeZone = sample.Metadata?.TimeZone;
        if(timeZone is null)
        {
            return utcInstant;
        }
        var offset = TimeSpan.FromSeconds((long)timeZone.SecondsFromGMT(moment));
        return utcInstant.ToOffset(offset);
    }

    public static StepsDto ToStepsDto(this HKQuantitySample sample)
    {
        var value = sample.Quantity.GetDoubleValue(HKUnit.Count);
        var startTime = sample.ToRecordingDateTimeOffset(sample.StartDate);
        var endTime = sample.ToRecordingDateTimeOffset(sample.EndDate);

        return new StepsDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = startTime, // Use start time as the representative timestamp
            Count = (long)value,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    public static WeightDto ToWeightDto(this HKQuantitySample sample)
    {
        var valueInGrams = sample.Quantity.GetDoubleValue(HKUnit.Gram);
        var value = Mass.FromGrams(valueInGrams).Kilograms;
        var timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate);

        return new WeightDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = timestamp,
            Value = value,
            Unit = Units.Kilogram
        };
    }

    public static HeightDto ToHeightDto(this HKQuantitySample sample)
    {
        var valueInMeters = sample.Quantity.GetDoubleValue(HKUnit.Meter);
        var value = Length.FromMeters(valueInMeters).Centimeters;
        var timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate);

        return new HeightDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = timestamp,
            Value = value,
            Unit = Units.Centimeter
        };
    }

    public static ActiveCaloriesBurnedDto ToActiveCaloriesBurnedDto(this HKQuantitySample sample)
    {
        var valueInKilocalories = sample.Quantity.GetDoubleValue(HKUnit.Kilocalorie);
        var startTime = sample.ToRecordingDateTimeOffset(sample.StartDate);
        var endTime = sample.ToRecordingDateTimeOffset(sample.EndDate);

        return new ActiveCaloriesBurnedDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = startTime, // Use start time as the representative timestamp
            Energy = valueInKilocalories,
            Unit = Units.Kilocalorie,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    public static HeartRateDto ToHeartRateDto(this HKQuantitySample sample, IReadOnlyList<HKQuantityValue> values)
    {
        var startTime = sample.ToRecordingDateTimeOffset(sample.StartDate);
        var endTime = sample.ToRecordingDateTimeOffset(sample.EndDate);

        var samples = values
            .Select(x => new HeartRateSample
            {
                Timestamp = sample.ToRecordingDateTimeOffset(x.Date),
                BeatsPerMinute = x.Quantity.GetDoubleValue(_beatsPerMinute)
            })
            .OrderBy(x => x.Timestamp)
            .ToList();

        return new HeartRateDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = startTime,
            Samples = samples,
            StartTime = startTime,
            EndTime = endTime,
            Unit = Units.BeatsPerMinute
        };
    }

    public static BodyFatDto ToBodyFatDto(this HKQuantitySample sample)
    {
        var decimalValue = sample.Quantity.GetDoubleValue(HKUnit.Percent); // HKUnit.Percent is 0-1
        var percentage = Ratio.FromDecimalFractions(decimalValue).Percent;
        var timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate);

        return new BodyFatDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = timestamp,
            Percentage = percentage,
            Unit = Units.Percent
        };
    }

    public static Vo2MaxDto ToVo2MaxDto(this HKQuantitySample sample)
    {
        var value = sample.Quantity.GetDoubleValue(HKUnit.FromString(Units.HKVo2Max));
        var timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate);

        return new Vo2MaxDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = timestamp,
            Value = value,
            Unit = Units.Vo2Max
        };
    }

    public static RestingHeartRateDto ToRestingHeartRateDto(this HKQuantitySample sample)
    {
        var timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate);

        return new RestingHeartRateDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = timestamp,
            BeatsPerMinute = sample.Quantity.GetDoubleValue(_beatsPerMinute),
            Unit = Units.BeatsPerMinute
        };
    }

    public static HeartRateVariabilitySdnnDto ToHeartRateVariabilitySdnnDto(this HKQuantitySample sample)
    {
        var timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate);

        return new HeartRateVariabilitySdnnDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = timestamp,
            Milliseconds = sample.Quantity.GetDoubleValue(_millisecond),
            Unit = Units.Millisecond
        };
    }

    [SupportedOSPlatform("ios18.0")]
    public static WorkoutEffortDto ToWorkoutEffortDto(this HKQuantitySample sample)
    {
        var startTime = sample.ToRecordingDateTimeOffset(sample.StartDate);
        var endTime = sample.ToRecordingDateTimeOffset(sample.EndDate);

        return new WorkoutEffortDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = startTime,
            Score = sample.Quantity.GetDoubleValue(HKUnit.AppleEffortScoreUnit),
            StartTime = startTime,
            EndTime = endTime
        };
    }

    public static OxygenSaturationDto ToOxygenSaturationDto(this HKQuantitySample sample)
    {
        var decimalValue = sample.Quantity.GetDoubleValue(HKUnit.Percent); // HKUnit.Percent is 0-1
        var timestamp = sample.ToRecordingDateTimeOffset(sample.StartDate);

        return new OxygenSaturationDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = timestamp,
            Percentage = Ratio.FromDecimalFractions(decimalValue).Percent,
            Unit = Units.Percent
        };
    }

    public static HydrationDto ToHydrationDto(this HKQuantitySample sample)
    {
        var startTime = sample.ToRecordingDateTimeOffset(sample.StartDate);
        var endTime = sample.ToRecordingDateTimeOffset(sample.EndDate);

        return new HydrationDto
        {
            Id = sample.Uuid.ToString(),
            DataOrigin = sample.SourceRevision?.Source?.BundleIdentifier,
            DataSdk = HealthDataSdk.AppleHealthKit,
            Device = CreateDeviceDetail(sample.Device),
            Timestamp = startTime,
            Volume = sample.Quantity.GetDoubleValue(HKUnit.Liter),
            Unit = Units.Liter,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    /// <summary>
    /// Converts an <see cref="IHealthWritable"/> DTO to an <see cref="HKObject"/> for a fresh write.
    /// Every produced sample carries a new sync identifier at version 1, so a later
    /// <c>UpdateHealthData</c> call can replace it atomically.
    /// </summary>
    public static HKObject? ToHKObject(this IHealthWritable dto)
    {
        return dto switch
        {
            StepsWriteData stepsWrite => stepsWrite.ToHKQuantitySample(),
            WeightWriteData weightWrite => weightWrite.ToHKQuantitySample(),
            HeightWriteData heightWrite => heightWrite.ToHKQuantitySample(),
            ActiveCaloriesBurnedWriteData caloriesWrite => caloriesWrite.ToHKQuantitySample(),
            HeartRateWriteData heartRateWrite => heartRateWrite.ToHKQuantitySample(),
            BodyFatWriteData bodyFatWrite => bodyFatWrite.ToHKQuantitySample(),
            Vo2MaxWriteData vo2MaxWrite => vo2MaxWrite.ToHKQuantitySample(),
            RestingHeartRateWriteData restingHeartRateWrite => restingHeartRateWrite.ToHKQuantitySample(),
            HeartRateVariabilitySdnnWriteData heartRateVariabilityWrite => heartRateVariabilityWrite.ToHKQuantitySample(),
            OxygenSaturationWriteData oxygenSaturationWrite => oxygenSaturationWrite.ToHKQuantitySample(),
            HydrationWriteData hydrationWrite => hydrationWrite.ToHKQuantitySample(),
            MindfulnessSessionWriteData mindfulnessSessionWrite => mindfulnessSessionWrite.ToHKCategorySample(CreateSyncMetadata()),
            StateOfMindWriteData stateOfMindWrite when OperatingSystem.IsIOSVersionAtLeast(18) => stateOfMindWrite.ToHKStateOfMind(CreateSyncMetadata()),
            _ => throw new NotImplementedException($"DTO type {dto.GetType().Name} is not implemented for write operation")
        };
    }

    /// <summary>
    /// Converts an <see cref="IHealthWritable"/> DTO to an <see cref="HKObject"/> stamped with the
    /// supplied sync identifier and version, rather than a fresh pair. Used by the update path to emit
    /// a replacement sample that HealthKit atomically swaps in for the existing record of the same
    /// sync identifier.
    /// </summary>
    public static HKObject? ToHKObjectWithSyncMetadata(this IHealthWritable dto, string syncId, int syncVersion)
    {
        var metadata = CreateSyncMetadata(syncId, syncVersion);
        return dto switch
        {
            StepsWriteData stepsWrite => stepsWrite.ToHKQuantitySample(metadata),
            WeightWriteData weightWrite => weightWrite.ToHKQuantitySample(metadata),
            HeightWriteData heightWrite => heightWrite.ToHKQuantitySample(metadata),
            ActiveCaloriesBurnedWriteData caloriesWrite => caloriesWrite.ToHKQuantitySample(metadata),
            HeartRateWriteData heartRateWrite => heartRateWrite.ToHKQuantitySample(metadata),
            BodyFatWriteData bodyFatWrite => bodyFatWrite.ToHKQuantitySample(metadata),
            Vo2MaxWriteData vo2MaxWrite => vo2MaxWrite.ToHKQuantitySample(metadata),
            RestingHeartRateWriteData restingHeartRateWrite => restingHeartRateWrite.ToHKQuantitySample(metadata),
            HeartRateVariabilitySdnnWriteData heartRateVariabilityWrite => heartRateVariabilityWrite.ToHKQuantitySample(metadata),
            OxygenSaturationWriteData oxygenSaturationWrite => oxygenSaturationWrite.ToHKQuantitySample(metadata),
            HydrationWriteData hydrationWrite => hydrationWrite.ToHKQuantitySample(metadata),
            MindfulnessSessionWriteData mindfulnessSessionWrite => mindfulnessSessionWrite.ToHKCategorySample(metadata),
            StateOfMindWriteData stateOfMindWrite when OperatingSystem.IsIOSVersionAtLeast(18) => stateOfMindWrite.ToHKStateOfMind(metadata),
            _ => throw new NotImplementedException($"DTO type {dto.GetType().Name} is not implemented for write operation")
        };
    }

    public static HKQuantitySample ToHKQuantitySample(this StepsDto dto)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.StepCount)!;
        var quantity = HKQuantity.FromQuantity(HKUnit.Count, dto.Count);
        var startDate = dto.StartTime.ToNSDate();
        var endDate = dto.EndTime.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, startDate, endDate, CreateSyncMetadata());
    }

    public static HKQuantitySample ToHKQuantitySample(this WeightDto dto)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.BodyMass)!;
        var valueInGrams = dto.Unit switch
        {
            Units.Kilogram => Mass.FromKilograms(dto.Value).Grams,
            Units.Pound => Mass.FromPounds(dto.Value).Grams,
            Units.Gram => dto.Value,
            _ => throw new ArgumentException($"Unsupported weight unit: '{dto.Unit}'. Use Units.Kilogram, Units.Pound, or Units.Gram.", nameof(dto))
        };
        var quantity = HKQuantity.FromQuantity(HKUnit.Gram, valueInGrams);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, CreateSyncMetadata());
    }

    public static HKQuantitySample ToHKQuantitySample(this HeightDto dto)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.Height)!;
        var valueInMeters = dto.Unit switch
        {
            Units.Centimeter => Length.FromCentimeters(dto.Value).Meters,
            Units.Meter => dto.Value,
            Units.Inch => Length.FromInches(dto.Value).Meters,
            Units.Foot => Length.FromFeet(dto.Value).Meters,
            _ => throw new ArgumentException($"Unsupported height unit: '{dto.Unit}'. Use Units.Centimeter, Units.Meter, Units.Inch, or Units.Foot.", nameof(dto))
        };
        var quantity = HKQuantity.FromQuantity(HKUnit.Meter, valueInMeters);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, CreateSyncMetadata());
    }

    public static HKQuantitySample ToHKQuantitySample(this ActiveCaloriesBurnedDto dto)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.ActiveEnergyBurned)!;
        var valueInKilocalories = dto.Unit switch
        {
            Units.Kilocalorie => dto.Energy,
            Units.Kilojoule => UnitsNet.Energy.FromKilojoules(dto.Energy).Kilocalories,
            _ => throw new ArgumentException($"Unsupported energy unit: '{dto.Unit}'. Use Units.Kilocalorie or Units.Kilojoule.", nameof(dto))
        };
        var quantity = HKQuantity.FromQuantity(HKUnit.Kilocalorie, valueInKilocalories);
        var startDate = dto.StartTime.ToNSDate();
        var endDate = dto.EndTime.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, startDate, endDate, CreateSyncMetadata());
    }

    public static HKQuantitySample ToHKQuantitySample(this BodyFatDto dto)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.BodyFatPercentage)!;
        var quantity = HKQuantity.FromQuantity(HKUnit.Percent, dto.Percentage / 100.0); // HealthKit expects 0-1 range
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, CreateSyncMetadata());
    }

    public static HKQuantitySample ToHKQuantitySample(this Vo2MaxDto dto)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.VO2Max)!;
        var unit = HKUnit.FromString(Units.HKVo2Max);
        var quantity = HKQuantity.FromQuantity(unit, dto.Value);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, CreateSyncMetadata());
    }

    // Write DTO converters. Each has two overloads: the parameterless one delegates to the metadata
    // overload with a fresh sync identifier (fresh-write path); the metadata overload is reused by
    // the update path to stamp an existing sync identifier + bumped version.

    public static HKQuantitySample ToHKQuantitySample(this StepsWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this StepsWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.StepCount)!;
        var quantity = HKQuantity.FromQuantity(HKUnit.Count, dto.Count);
        var startDate = dto.StartTime.ToNSDate();
        var endDate = dto.EndTime.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, startDate, endDate, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this WeightWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this WeightWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.BodyMass)!;
        var valueInGrams = dto.Unit switch
        {
            MassUnit.Kilogram => Mass.FromKilograms(dto.Value).Grams,
            MassUnit.Pound => Mass.FromPounds(dto.Value).Grams,
            MassUnit.Gram => dto.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(dto.Unit), dto.Unit, null)
        };
        var quantity = HKQuantity.FromQuantity(HKUnit.Gram, valueInGrams);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this HeightWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this HeightWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.Height)!;
        var valueInMeters = dto.Unit switch
        {
            LengthUnit.Centimeter => Length.FromCentimeters(dto.Value).Meters,
            LengthUnit.Meter => dto.Value,
            LengthUnit.Inch => Length.FromInches(dto.Value).Meters,
            LengthUnit.Foot => Length.FromFeet(dto.Value).Meters,
            _ => throw new ArgumentOutOfRangeException(nameof(dto.Unit), dto.Unit, null)
        };
        var quantity = HKQuantity.FromQuantity(HKUnit.Meter, valueInMeters);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this ActiveCaloriesBurnedWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this ActiveCaloriesBurnedWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.ActiveEnergyBurned)!;
        var valueInKilocalories = dto.Unit switch
        {
            EnergyUnit.Kilocalorie => dto.Energy,
            EnergyUnit.Kilojoule => UnitsNet.Energy.FromKilojoules(dto.Energy).Kilocalories,
            _ => throw new ArgumentOutOfRangeException(nameof(dto.Unit), dto.Unit, null)
        };
        var quantity = HKQuantity.FromQuantity(HKUnit.Kilocalorie, valueInKilocalories);
        var startDate = dto.StartTime.ToNSDate();
        var endDate = dto.EndTime.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, startDate, endDate, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this HeartRateWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this HeartRateWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.HeartRate)!;
        var value = dto.ToHKQuantityValues().Single();

        return HKQuantitySample.FromType(quantityType, value.Quantity, value.Date, value.Date, metadata);
    }

    /// <summary>
    /// The values of a DTO that HealthKit stores as a series, or an empty list for a DTO that is one plain sample.
    /// </summary>
    public static IReadOnlyList<HKQuantityValue> ToHKSeriesValues(this IHealthWritable dto)
    {
        return dto switch
        {
            HeartRateWriteData heartRateWrite when heartRateWrite.Samples.Count > 1 => heartRateWrite.ToHKQuantityValues(),
            _ => []
        };
    }

    private static List<HKQuantityValue> ToHKQuantityValues(this HeartRateWriteData dto)
    {
        return dto.Samples
            .OrderBy(x => x.Timestamp)
            .Select(x => new HKQuantityValue(x.Timestamp.ToNSDate(), HKQuantity.FromQuantity(_beatsPerMinute, x.BeatsPerMinute)))
            .ToList();
    }

    public static HKQuantitySample ToHKQuantitySample(this BodyFatWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this BodyFatWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.BodyFatPercentage)!;
        var quantity = HKQuantity.FromQuantity(HKUnit.Percent, dto.Percentage / 100.0);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this Vo2MaxWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this Vo2MaxWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.VO2Max)!;
        var unit = HKUnit.FromString(Units.HKVo2Max);
        var quantity = HKQuantity.FromQuantity(unit, dto.Value);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this RestingHeartRateWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this RestingHeartRateWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.RestingHeartRate)!;
        var quantity = HKQuantity.FromQuantity(_beatsPerMinute, dto.BeatsPerMinute);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this HeartRateVariabilitySdnnWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this HeartRateVariabilitySdnnWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.HeartRateVariabilitySdnn)!;
        var quantity = HKQuantity.FromQuantity(_millisecond, dto.Milliseconds);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this OxygenSaturationWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this OxygenSaturationWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.OxygenSaturation)!;
        var quantity = HKQuantity.FromQuantity(HKUnit.Percent, dto.Percentage / 100.0);
        var date = dto.Timestamp.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, date, date, metadata);
    }

    public static HKQuantitySample ToHKQuantitySample(this HydrationWriteData dto)
        => dto.ToHKQuantitySample(CreateSyncMetadata());

    public static HKQuantitySample ToHKQuantitySample(this HydrationWriteData dto, NSDictionary metadata)
    {
        var quantityType = HKQuantityType.Create(HKQuantityTypeIdentifier.DietaryWater)!;
        var quantity = HKQuantity.FromQuantity(HKUnit.Liter, dto.Volume);
        var startDate = dto.StartTime.ToNSDate();
        var endDate = dto.EndTime.ToNSDate();

        return HKQuantitySample.FromType(quantityType, quantity, startDate, endDate, metadata);
    }
}
