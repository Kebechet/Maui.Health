using System.Collections;
using System.Diagnostics;
using Android.Runtime;
using AndroidX.Health.Connect.Client.Records;
using AndroidX.Health.Connect.Client.Records.Metadata;
using AndroidX.Health.Connect.Client.Units;
using Kebechet.Types.Health.Constants;
using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.Extensions;
using Kebechet.Types.Health.Models;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Maui.Health.Constants;
using Maui.Health.Platforms.Android.Helpers;
using Maui.Health.Platforms.Android.Reflection.Units;
using static Maui.Health.Platforms.Android.AndroidConstant;
using StepsRecord = AndroidX.Health.Connect.Client.Records.StepsRecord;
using WeightRecord = AndroidX.Health.Connect.Client.Records.WeightRecord;
using HeightRecord = AndroidX.Health.Connect.Client.Records.HeightRecord;
using ActiveCaloriesBurnedRecord = AndroidX.Health.Connect.Client.Records.ActiveCaloriesBurnedRecord;
using HeartRateRecord = AndroidX.Health.Connect.Client.Records.HeartRateRecord;
using ExerciseSessionRecord = AndroidX.Health.Connect.Client.Records.ExerciseSessionRecord;
using HealthDeviceType = Android.Health.Connect.DataTypes.HealthDeviceType;
using Device = AndroidX.Health.Connect.Client.Records.Metadata.Device;

namespace Maui.Health.Platforms.Android.Extensions;

internal static class HealthRecordExtensions
{
    public static List<TDto> ToDtoList<TDto>(this IList records)
        where TDto : HealthMetricBase
    {
        var results = new List<TDto>();

        foreach (var record in records)
        {
            if (record is not Java.Lang.Object javaObject)
            {
                continue;
            }

            var dto = javaObject.ToDto<TDto>();
            if (dto is not null)
            {
                results.Add(dto);
            }
        }

        return results;
    }

    public static TDto? ToDto<TDto>(this Java.Lang.Object record)
        where TDto : HealthMetricBase
    {
        return typeof(TDto).Name switch
        {
            nameof(StepsDto) => record.ToStepsDto() as TDto,
            nameof(WeightDto) => record.ToWeightDto() as TDto,
            nameof(HeightDto) => record.ToHeightDto() as TDto,
            nameof(ActiveCaloriesBurnedDto) => record.ToActiveCaloriesBurnedDto() as TDto,
            nameof(HeartRateDto) => record.ToHeartRateDto() as TDto,
            nameof(BodyFatDto) => record.ToBodyFatDto() as TDto,
            nameof(Vo2MaxDto) => record.ToVo2MaxDto() as TDto,
            nameof(RestingHeartRateDto) => record.ToRestingHeartRateDto() as TDto,
            nameof(HeartRateVariabilityRmssdDto) => record.ToHeartRateVariabilityRmssdDto() as TDto,
            nameof(OxygenSaturationDto) => record.ToOxygenSaturationDto() as TDto,
            nameof(HydrationDto) => record.ToHydrationDto() as TDto,
            nameof(MindfulnessSessionDto) => record.ToMindfulnessSessionDto() as TDto,
            nameof(SleepSessionDto) => record.ToSleepSessionDto() as TDto,
            //nameof(BloodPressureDto) => record.ToBloodPressureDto() as TDto,
            _ => null
        };
    }

    internal static DeviceDetail? CreateDeviceDetail(Device? metadataDevice)
    {
        if (metadataDevice is null)
        {
            return null;
        }

        string? deviceType = null;
        if (Enum.IsDefined(typeof(HealthDeviceType), metadataDevice.Type))
        {
            var healthDeviceType = (HealthDeviceType)metadataDevice.Type;
            deviceType = healthDeviceType.ToString();
        }

        return new DeviceDetail
        {
            DeviceType = deviceType,
            Manufacturer = metadataDevice.Manufacturer,
            Model = metadataDevice.Model
        };
    }

    public static StepsDto? ToStepsDto(this Java.Lang.Object record)
    {
        if (record is not StepsRecord stepsRecord)
        {
            return null;
        }

        var startTime = stepsRecord.StartTime.ToDateTimeOffset().RebaseToOffset(stepsRecord.StartZoneOffset.ToTimeSpan());
        var endTime = stepsRecord.EndTime.ToDateTimeOffset().RebaseToOffset(stepsRecord.EndZoneOffset.ToTimeSpan());

        return new StepsDto
        {
            Id = stepsRecord.Metadata.Id,
            DataOrigin = stepsRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(stepsRecord.Metadata.Device),
            Timestamp = startTime,
            Count = stepsRecord.Count,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    public static WeightDto? ToWeightDto(this Java.Lang.Object record)
    {
        if (record is not WeightRecord weightRecord)
        {
            return null;
        }

        var timestamp = weightRecord.Time.ToDateTimeOffset().RebaseToOffset(weightRecord.ZoneOffset.ToTimeSpan());
        var weightValue = weightRecord.Weight.ExtractMassValue();

        return new WeightDto
        {
            Id = weightRecord.Metadata.Id,
            DataOrigin = weightRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(weightRecord.Metadata.Device),
            Timestamp = timestamp,
            Value = weightValue,
            Unit = Units.Kilogram
        };
    }

    public static HeightDto? ToHeightDto(this Java.Lang.Object record)
    {
        if (record is not HeightRecord heightRecord)
        {
            return null;
        }

        var timestamp = heightRecord.Time.ToDateTimeOffset().RebaseToOffset(heightRecord.ZoneOffset.ToTimeSpan());
        var heightValue = heightRecord.Height.ExtractLengthValue();

        return new HeightDto
        {
            Id = heightRecord.Metadata.Id,
            DataOrigin = heightRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(heightRecord.Metadata.Device),
            Timestamp = timestamp,
            Value = heightValue,
            Unit = Units.Centimeter
        };
    }

    public static ActiveCaloriesBurnedDto? ToActiveCaloriesBurnedDto(this Java.Lang.Object record)
    {
        if (record is not ActiveCaloriesBurnedRecord caloriesRecord)
        {
            return null;
        }

        var startTime = caloriesRecord.StartTime.ToDateTimeOffset().RebaseToOffset(caloriesRecord.StartZoneOffset.ToTimeSpan());
        var endTime = caloriesRecord.EndTime.ToDateTimeOffset().RebaseToOffset(caloriesRecord.EndZoneOffset.ToTimeSpan());
        var energyValue = caloriesRecord.Energy.ExtractEnergyValue();

        return new ActiveCaloriesBurnedDto
        {
            Id = caloriesRecord.Metadata.Id,
            DataOrigin = caloriesRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(caloriesRecord.Metadata.Device),
            Timestamp = startTime,
            Energy = energyValue,
            Unit = Units.Kilocalorie,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    public static HeartRateDto? ToHeartRateDto(this Java.Lang.Object record)
    {
        if (record is not HeartRateRecord heartRateRecord)
        {
            return null;
        }

        var startOffset = heartRateRecord.StartZoneOffset.ToTimeSpan();
        var startTime = heartRateRecord.StartTime.ToDateTimeOffset().RebaseToOffset(startOffset);
        var endTime = heartRateRecord.EndTime.ToDateTimeOffset().RebaseToOffset(heartRateRecord.EndZoneOffset.ToTimeSpan());

        // Each sample and its time are disposed at once. The garbage collector cannot free them while their record is
        // alive, and Android allows 52,000 such references: reading a day with a value every few seconds reaches it.
        // https://learn.microsoft.com/en-us/previous-versions/xamarin/android/troubleshooting/troubleshooting
        var samples = new List<HeartRateSample>();
        foreach (var nativeSample in heartRateRecord.Samples)
        {
            using (nativeSample)
            using (var time = nativeSample.Time)
            {
                samples.Add(new HeartRateSample
                {
                    Timestamp = time.ToDateTimeOffset().RebaseToOffset(startOffset),
                    BeatsPerMinute = nativeSample.BeatsPerMinute
                });
            }
        }

        return new HeartRateDto
        {
            Id = heartRateRecord.Metadata.Id,
            DataOrigin = heartRateRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(heartRateRecord.Metadata.Device),
            Timestamp = startTime,
            Samples = [.. samples.OrderBy(x => x.Timestamp)],
            StartTime = startTime,
            EndTime = endTime,
            Unit = Units.BeatsPerMinute
        };
    }


    public static BodyFatDto? ToBodyFatDto(this Java.Lang.Object record)
    {
        if (record is not BodyFatRecord bodyFatRecord)
        {
            return null;
        }

        var timestamp = bodyFatRecord.Time.ToDateTimeOffset().RebaseToOffset(bodyFatRecord.ZoneOffset.ToTimeSpan());
        var percentage = bodyFatRecord.Percentage.ExtractPercentageValue();

        return new BodyFatDto
        {
            Id = bodyFatRecord.Metadata.Id,
            DataOrigin = bodyFatRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(bodyFatRecord.Metadata.Device),
            Timestamp = timestamp,
            Percentage = percentage,
            Unit = Units.Percent
        };
    }

    public static Vo2MaxDto? ToVo2MaxDto(this Java.Lang.Object record)
    {
        if (record is not Vo2MaxRecord vo2MaxRecord)
        {
            return null;
        }

        var timestamp = vo2MaxRecord.Time.ToDateTimeOffset().RebaseToOffset(vo2MaxRecord.ZoneOffset.ToTimeSpan());
        // Extract VO2Max value using reflection - try common property names
        var value = ((Java.Lang.Object)vo2MaxRecord).ExtractVo2MaxValue();

        return new Vo2MaxDto
        {
            Id = vo2MaxRecord.Metadata.Id,
            DataOrigin = vo2MaxRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(vo2MaxRecord.Metadata.Device),
            Timestamp = timestamp,
            Value = value,
            Unit = Units.Vo2Max
        };
    }

    public static RestingHeartRateDto? ToRestingHeartRateDto(this Java.Lang.Object record)
    {
        if (record is not RestingHeartRateRecord restingHeartRateRecord)
        {
            return null;
        }

        var timestamp = restingHeartRateRecord.Time.ToDateTimeOffset().RebaseToOffset(restingHeartRateRecord.ZoneOffset.ToTimeSpan());

        return new RestingHeartRateDto
        {
            Id = restingHeartRateRecord.Metadata.Id,
            DataOrigin = restingHeartRateRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(restingHeartRateRecord.Metadata.Device),
            Timestamp = timestamp,
            BeatsPerMinute = restingHeartRateRecord.BeatsPerMinute,
            Unit = Units.BeatsPerMinute
        };
    }

    public static HeartRateVariabilityRmssdDto? ToHeartRateVariabilityRmssdDto(this Java.Lang.Object record)
    {
        if (record is not HeartRateVariabilityRmssdRecord heartRateVariabilityRmssdRecord)
        {
            return null;
        }

        var timestamp = heartRateVariabilityRmssdRecord.Time.ToDateTimeOffset().RebaseToOffset(heartRateVariabilityRmssdRecord.ZoneOffset.ToTimeSpan());

        return new HeartRateVariabilityRmssdDto
        {
            Id = heartRateVariabilityRmssdRecord.Metadata.Id,
            DataOrigin = heartRateVariabilityRmssdRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(heartRateVariabilityRmssdRecord.Metadata.Device),
            Timestamp = timestamp,
            Milliseconds = heartRateVariabilityRmssdRecord.HeartRateVariabilityMillis,
            Unit = Units.Millisecond
        };
    }

    public static OxygenSaturationDto? ToOxygenSaturationDto(this Java.Lang.Object record)
    {
        if (record is not OxygenSaturationRecord oxygenSaturationRecord)
        {
            return null;
        }

        var timestamp = oxygenSaturationRecord.Time.ToDateTimeOffset().RebaseToOffset(oxygenSaturationRecord.ZoneOffset.ToTimeSpan());

        return new OxygenSaturationDto
        {
            Id = oxygenSaturationRecord.Metadata.Id,
            DataOrigin = oxygenSaturationRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(oxygenSaturationRecord.Metadata.Device),
            Timestamp = timestamp,
            Percentage = oxygenSaturationRecord.Percentage.Value,
            Unit = Units.Percent
        };
    }

    public static HydrationDto? ToHydrationDto(this Java.Lang.Object record)
    {
        if (record is not HydrationRecord hydrationRecord)
        {
            return null;
        }

        var startTime = hydrationRecord.StartTime.ToDateTimeOffset().RebaseToOffset(hydrationRecord.StartZoneOffset.ToTimeSpan());
        var endTime = hydrationRecord.EndTime.ToDateTimeOffset().RebaseToOffset(hydrationRecord.EndZoneOffset.ToTimeSpan());

        return new HydrationDto
        {
            Id = hydrationRecord.Metadata.Id,
            DataOrigin = hydrationRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(hydrationRecord.Metadata.Device),
            Timestamp = startTime,
            Volume = hydrationRecord.Volume.Liters,
            Unit = Units.Liter,
            StartTime = startTime,
            EndTime = endTime
        };
    }

    public static MindfulnessSessionDto? ToMindfulnessSessionDto(this Java.Lang.Object record)
    {
        if (record is not MindfulnessSessionRecord mindfulnessSessionRecord)
        {
            return null;
        }

        var startTime = mindfulnessSessionRecord.StartTime.ToDateTimeOffset().RebaseToOffset(mindfulnessSessionRecord.StartZoneOffset.ToTimeSpan());
        var endTime = mindfulnessSessionRecord.EndTime.ToDateTimeOffset().RebaseToOffset(mindfulnessSessionRecord.EndZoneOffset.ToTimeSpan());

        return new MindfulnessSessionDto
        {
            Id = mindfulnessSessionRecord.Metadata.Id,
            DataOrigin = mindfulnessSessionRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(mindfulnessSessionRecord.Metadata.Device),
            Timestamp = startTime,
            SessionType = ToMindfulnessSessionType(mindfulnessSessionRecord.MindfulnessSessionType),
            Title = ToTextOrNull(mindfulnessSessionRecord.Title),
            Notes = ToTextOrNull(mindfulnessSessionRecord.Notes),
            StartTime = startTime,
            EndTime = endTime
        };
    }

    /// <summary>
    /// AndroidX reads the missing title or notes of a mindfulness session as the text "null": it calls toString() on
    /// them, and ?.toString() for every other record. Remove this with the AndroidX release that does the same here.
    /// https://github.com/androidx/androidx/blob/androidx-main/health/connect/connect-client/src/main/java/androidx/health/connect/client/impl/platform/records/RecordConverters.kt
    /// </summary>
    private static string? ToTextOrNull(string? text)
    {
        return text == "null"
            ? null
            : text;
    }

    private static MindfulnessSessionType? ToMindfulnessSessionType(int mindfulnessSessionType)
    {
        return mindfulnessSessionType switch
        {
            MindfulnessSessionRecord.MindfulnessSessionTypeMeditation => MindfulnessSessionType.Meditation,
            MindfulnessSessionRecord.MindfulnessSessionTypeBreathing => MindfulnessSessionType.Breathing,
            MindfulnessSessionRecord.MindfulnessSessionTypeMusic => MindfulnessSessionType.Music,
            MindfulnessSessionRecord.MindfulnessSessionTypeMovement => MindfulnessSessionType.Movement,
            MindfulnessSessionRecord.MindfulnessSessionTypeUnguided => MindfulnessSessionType.Unguided,
            _ => null
        };
    }

    public static SleepSessionDto? ToSleepSessionDto(this Java.Lang.Object record)
    {
        if (record is not SleepSessionRecord sleepSessionRecord)
        {
            return null;
        }

        var startOffset = sleepSessionRecord.StartZoneOffset.ToTimeSpan();
        var startTime = sleepSessionRecord.StartTime.ToDateTimeOffset().RebaseToOffset(startOffset);
        var endTime = sleepSessionRecord.EndTime.ToDateTimeOffset().RebaseToOffset(sleepSessionRecord.EndZoneOffset.ToTimeSpan());
        var stages = sleepSessionRecord.Stages.Select(x => new SleepStage
        {
            StartTime = x.StartTime.ToDateTimeOffset().RebaseToOffset(startOffset),
            EndTime = x.EndTime.ToDateTimeOffset().RebaseToOffset(startOffset),
            Type = ToSleepStageType(x.GetStage())
        });

        return new SleepSessionDto
        {
            Id = sleepSessionRecord.Metadata.Id,
            DataOrigin = sleepSessionRecord.Metadata.DataOrigin.PackageName,
            DataSdk = HealthDataSdk.GoogleHealthConnect,
            Device = CreateDeviceDetail(sleepSessionRecord.Metadata.Device),
            Timestamp = startTime,
            StartTime = startTime,
            EndTime = endTime,
            Title = sleepSessionRecord.Title,
            Notes = sleepSessionRecord.Notes,
            Stages = [.. stages.OrderBy(x => x.StartTime)]
        };
    }

    private static SleepStageType ToSleepStageType(int stage)
    {
        return stage switch
        {
            SleepSessionRecord.StageTypeAwake => SleepStageType.Awake,
            SleepSessionRecord.StageTypeAwakeInBed => SleepStageType.AwakeInBed,
            SleepSessionRecord.StageTypeOutOfBed => SleepStageType.OutOfBed,
            SleepSessionRecord.StageTypeSleeping => SleepStageType.Sleeping,
            SleepSessionRecord.StageTypeLight => SleepStageType.Light,
            SleepSessionRecord.StageTypeDeep => SleepStageType.Deep,
            SleepSessionRecord.StageTypeRem => SleepStageType.Rem,
            _ => SleepStageType.Unknown
        };
    }

    //public static BloodPressureDto? ToBloodPressureDto(this Java.Lang.Object record)
    //{
    //    if (record is not BloodPressureRecord bpRecord)
    //        return null;

    //    var timestamp = DateTimeOffset.FromUnixTimeMilliseconds(bpRecord.Time.ToEpochMilli());
    //    var systolic = bpRecord.Systolic.ExtractPressureValue();
    //    var diastolic = bpRecord.Diastolic.ExtractPressureValue();

    //    return new BloodPressureDto
    //    {
    //        Id = bpRecord.Metadata.Id,
    //        DataOrigin = bpRecord.Metadata.DataOrigin.PackageName,
    //        Timestamp = timestamp,
    //        Systolic = systolic,
    //        Diastolic = diastolic,
    //        Unit = "mmHg"
    //    };
    //}

    public static double ExtractMassValue(this Java.Lang.Object mass)
    {
        try
        {
            if (mass.TryOfficialUnitsApi("KILOGRAMS", out double officialValue))
            {
                return officialValue;
            }

            // See ExtractEnergyValue: the raw `value` field below is in grams on the platform Health Connect but in
            // kilograms on the Health Connect app of Android 13 and older.
            if (mass.TryCallMethod("getKilograms", out double kilograms))
            {
                return kilograms;
            }

            if (mass.TryGetPropertyValue("inKilograms", out double value1))
            {
                return value1;
            }

            if (mass.TryCallMethod("inKilograms", out double value2))
            {
                return value2;
            }

            if (mass.TryCallMethod("getInKilograms", out double value3))
            {
                return value3;
            }

            if (mass.TryGetPropertyValue("value", out double value4))
            {
                return UnitsNet.Mass.FromGrams(value4).Kilograms;
            }

            if (mass.TryCallMethod("getValue", out double value5))
            {
                return UnitsNet.Mass.FromGrams(value5).Kilograms;
            }

            var stringValue = mass.ToString();
            if (stringValue.TryParseFromString(out double value6))
            {
                return UnitsNet.Mass.FromGrams(value6).Kilograms;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error extracting mass value: {ex.Message}");
        }

        return Defaults.FallbackWeightKg;
    }

    public static double ExtractLengthValue(this Java.Lang.Object length)
    {
        try
        {
            if (length.TryOfficialUnitsApi("METERS", out double officialValue))
            {
                return UnitsNet.Length.FromMeters(officialValue).Centimeters;
            }

            // See ExtractEnergyValue: ask the SDK for meters instead of assuming the raw `value` field is in meters.
            if (length.TryCallMethod("getMeters", out double meters))
            {
                return UnitsNet.Length.FromMeters(meters).Centimeters;
            }

            if (length.TryGetPropertyValue("value", out double value1))
            {
                return UnitsNet.Length.FromMeters(value1).Centimeters;
            }

            if (length.TryGetPropertyValue("inMeters", out double value2))
            {
                return UnitsNet.Length.FromMeters(value2).Centimeters;
            }

            if (length.TryCallMethod("inMeters", out double value3))
            {
                return UnitsNet.Length.FromMeters(value3).Centimeters;
            }

            if (length.TryCallMethod("getValue", out double value4))
            {
                return UnitsNet.Length.FromMeters(value4).Centimeters;
            }

            var stringValue = length.ToString();
            if (stringValue.TryParseFromString(out double value5))
            {
                return UnitsNet.Length.FromMeters(value5).Centimeters;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error extracting length value: {ex.Message}");
        }

        return Defaults.FallbackHeightCm;
    }

    /// <summary>
    /// The number of a total or an average, in the unit that <c>HealthServiceAndroid.GetAggregateMetricInfo</c> names for it.
    /// </summary>
    public static double ExtractAggregateNumber(this Java.Lang.Object value)
    {
        return value switch
        {
            Java.Lang.Number number => number.DoubleValue(),
            Mass mass => mass.Kilograms,
            Volume volume => volume.Liters,
            _ => value.ExtractEnergyValue()
        };
    }

    public static double ExtractEnergyValue(this Java.Lang.Object energy)
    {
        try
        {
            if (energy.TryOfficialUnitsApi("KILOCALORIES", out double officialValue))
            {
                return officialValue;
            }

            // The SDK's Energy carries its own unit and converts on request. Its raw `value` field, read further down,
            // is in calories for a record but in kilocalories for an aggregate, and on the Health Connect app of
            // Android 13 and older for a record too, so it cannot be trusted without the unit.
            if (energy.TryCallMethod("getKilocalories", out double kilocalories))
            {
                return kilocalories;
            }

            if (energy.TryGetPropertyValue("inKilocalories", out double value1))
            {
                return value1;
            }

            if (energy.TryCallMethod("inKilocalories", out double value2))
            {
                return value2;
            }

            if (energy.TryCallMethod("getInKilocalories", out double value3))
            {
                return value3;
            }

            if (energy.TryGetPropertyValue("value", out double value4))
            {
                return UnitsNet.Energy.FromCalories(value4).Kilocalories;
            }

            if (energy.TryCallMethod("getValue", out double value5))
            {
                return UnitsNet.Energy.FromCalories(value5).Kilocalories;
            }

            var stringValue = energy.ToString();
            if (stringValue.TryParseFromString(out double value6))
            {
                return UnitsNet.Energy.FromCalories(value6).Kilocalories;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error extracting energy value: {ex.Message}");
        }

        return Defaults.FallbackValue;
    }

    public static double ExtractPercentageValue(this Java.Lang.Object percentage)
    {
        try
        {
            if (percentage.TryOfficialUnitsApi("PERCENT", out double officialValue))
            {
                return officialValue;
            }

            if (percentage.TryGetPropertyValue("value", out double value1))
            {
                return value1;
            }

            if (percentage.TryCallMethod("getValue", out double value2))
            {
                return value2;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error extracting percentage value: {ex.Message}");
        }

        return Defaults.FallbackValue;
    }

    public static double ExtractVo2MaxValue(this Java.Lang.Object vo2Max)
    {
        try
        {
            // Field name is vo2MillilitersPerMinuteKilogram (not vo2MaxMillilitersPerMinuteKilogram)
            if (vo2Max.TryGetPropertyValue("vo2MillilitersPerMinuteKilogram", out double vo2Value))
            {
                return vo2Value;
            }

            if (vo2Max.TryCallMethod("getVo2MillilitersPerMinuteKilogram", out double vo2Value2))
            {
                return vo2Value2;
            }

            if (vo2Max.TryGetPropertyValue("value", out double value1))
            {
                return value1;
            }

            if (vo2Max.TryCallMethod("getValue", out double value2))
            {
                return value2;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error extracting VO2Max value: {ex.Message}");
        }

        return Defaults.FallbackValue;
    }

    public static double ExtractPressureValue(this Java.Lang.Object pressure)
    {
        try
        {
            if (pressure.TryOfficialUnitsApi("MILLIMETERS_OF_MERCURY", out double officialValue))
            {
                return officialValue;
            }

            if (pressure.TryGetPropertyValue("inMillimetersOfMercury", out double value1))
            {
                return value1;
            }

            if (pressure.TryCallMethod("inMillimetersOfMercury", out double value2))
            {
                return value2;
            }

            if (pressure.TryGetPropertyValue("value", out double value3))
            {
                return value3;
            }

            if (pressure.TryCallMethod("getValue", out double value4))
            {
                return value4;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error extracting pressure value: {ex.Message}");
        }

        return Defaults.FallbackValue;
    }

    public static Java.Lang.Object? ToAndroidRecord(this IHealthWritable dto, string? recordId = null)
    {
        return dto switch
        {
            StepsWriteData stepsWrite => stepsWrite.ToStepsRecord(recordId),
            WeightWriteData weightWrite => weightWrite.ToWeightRecord(recordId),
            HeightWriteData heightWrite => heightWrite.ToHeightRecord(recordId),
            ActiveCaloriesBurnedWriteData caloriesWrite => caloriesWrite.ToActiveCaloriesBurnedRecord(recordId),
            HeartRateWriteData heartRateWrite => heartRateWrite.ToHeartRateRecord(recordId),
            BodyFatWriteData bodyFatWrite => bodyFatWrite.ToBodyFatRecord(recordId),
            Vo2MaxWriteData vo2MaxWrite => vo2MaxWrite.ToVo2MaxRecord(recordId),
            RestingHeartRateWriteData restingHeartRateWrite => restingHeartRateWrite.ToRestingHeartRateRecord(recordId),
            HeartRateVariabilityRmssdWriteData heartRateVariabilityWrite => heartRateVariabilityWrite.ToHeartRateVariabilityRmssdRecord(recordId),
            OxygenSaturationWriteData oxygenSaturationWrite => oxygenSaturationWrite.ToOxygenSaturationRecord(recordId),
            HydrationWriteData hydrationWrite => hydrationWrite.ToHydrationRecord(recordId),
            MindfulnessSessionWriteData mindfulnessSessionWrite => mindfulnessSessionWrite.ToMindfulnessSessionRecord(recordId),
            SleepSessionWriteData sleepSessionWrite => sleepSessionWrite.ToSleepSessionRecord(recordId),
            _ => null
        };
    }

    /// <summary>
    /// Builds the <see cref="Metadata"/> to attach to a freshly-converted Health Connect record.
    /// When <paramref name="recordId"/> is <c>null</c> (the default, used by <c>WriteHealthData</c>)
    /// the record is a new insert and the platform assigns an ID. When a value is supplied
    /// (used by <c>UpdateHealthData</c>) the record is an in-place update targeting that ID
    /// via Health Connect's <c>Metadata.manualEntryWithId</c> factory.
    /// </summary>
    private static Metadata BuildManualEntryMetadata(string? recordId)
        => recordId is null
            ? Metadata.ManualEntry()
            : Metadata.ManualEntryWithId(recordId);

    public static StepsRecord ToStepsRecord(this StepsDto dto)
    {
        var offset = ZoneOffsetExtensions.GetCurrent();

        return new StepsRecord(
            dto.StartTime.ToJavaInstant()!,
            offset,
            dto.EndTime.ToJavaInstant()!,
            offset,
            dto.Count,
            Metadata.ManualEntry()
        );
    }

    public static WeightRecord ToWeightRecord(this WeightDto dto)
    {
        var valueInKilograms = dto.Unit switch
        {
            Units.Kilogram => dto.Value,
            Units.Pound => UnitsNet.Mass.FromPounds(dto.Value).Kilograms,
            Units.Gram => UnitsNet.Mass.FromGrams(dto.Value).Kilograms,
            _ => throw new ArgumentException($"Unsupported weight unit: '{dto.Unit}'. Use Units.Kilogram, Units.Pound, or Units.Gram.", nameof(dto))
        };

        var mass = MassReflection.FromKilograms(valueInKilograms);

        return new WeightRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            mass,
            Metadata.ManualEntry()
        );
    }

    public static HeightRecord ToHeightRecord(this HeightDto dto)
    {
        var valueInMeters = dto.Unit switch
        {
            Units.Centimeter => UnitsNet.Length.FromCentimeters(dto.Value).Meters,
            Units.Meter => dto.Value,
            Units.Inch => UnitsNet.Length.FromInches(dto.Value).Meters,
            Units.Foot => UnitsNet.Length.FromFeet(dto.Value).Meters,
            _ => throw new ArgumentException($"Unsupported height unit: '{dto.Unit}'. Use Units.Centimeter, Units.Meter, Units.Inch, or Units.Foot.", nameof(dto))
        };

        var length = LengthReflection.FromMeters(valueInMeters);

        return new HeightRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            length,
            Metadata.ManualEntry()
        );
    }

    public static ActiveCaloriesBurnedRecord ToActiveCaloriesBurnedRecord(this ActiveCaloriesBurnedDto dto)
    {
        var valueInKilocalories = dto.Unit switch
        {
            Units.Kilocalorie => dto.Energy,
            Units.Kilojoule => UnitsNet.Energy.FromKilojoules(dto.Energy).Kilocalories,
            _ => throw new ArgumentException($"Unsupported energy unit: '{dto.Unit}'. Use Units.Kilocalorie or Units.Kilojoule.", nameof(dto))
        };

        var offset = ZoneOffsetExtensions.GetCurrent();
        var energy = EnergyReflection.FromKilocalories(valueInKilocalories);

        return new ActiveCaloriesBurnedRecord(
            dto.StartTime.ToJavaInstant()!,
            offset,
            dto.EndTime.ToJavaInstant()!,
            offset,
            energy,
            Metadata.ManualEntry()
        );
    }

    public static BodyFatRecord ToBodyFatRecord(this BodyFatDto dto)
    {
        return new BodyFatRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            new Percentage(dto.Percentage),
            Metadata.ManualEntry()
        );
    }

    public static Vo2MaxRecord ToVo2MaxRecord(this Vo2MaxDto dto)
    {
        // MeasurementMethod constants: 0 = Other, 1 = Metabolic cart, 2 = Heart rate ratio, 3 = Cooper test, 4 = Multistage fitness test, 5 = Rockport fitness test
        const int measurementMethodOther = 0;

        return new Vo2MaxRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            Metadata.ManualEntry(),
            dto.Value,
            measurementMethodOther
        );
    }

    // Write DTO converters

    public static StepsRecord ToStepsRecord(this StepsWriteData dto, string? recordId = null)
    {
        var offset = ZoneOffsetExtensions.GetCurrent();

        return new StepsRecord(
            dto.StartTime.ToJavaInstant()!,
            offset,
            dto.EndTime.ToJavaInstant()!,
            offset,
            dto.Count,
            BuildManualEntryMetadata(recordId)
        );
    }

    public static WeightRecord ToWeightRecord(this WeightWriteData dto, string? recordId = null)
    {
        var valueInKilograms = dto.Unit switch
        {
            MassUnit.Kilogram => dto.Value,
            MassUnit.Pound => UnitsNet.Mass.FromPounds(dto.Value).Kilograms,
            MassUnit.Gram => UnitsNet.Mass.FromGrams(dto.Value).Kilograms,
            _ => throw new ArgumentOutOfRangeException(nameof(dto.Unit), dto.Unit, null)
        };

        var mass = MassReflection.FromKilograms(valueInKilograms);

        return new WeightRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            mass,
            BuildManualEntryMetadata(recordId)
        );
    }

    public static HeightRecord ToHeightRecord(this HeightWriteData dto, string? recordId = null)
    {
        var valueInMeters = dto.Unit switch
        {
            LengthUnit.Centimeter => UnitsNet.Length.FromCentimeters(dto.Value).Meters,
            LengthUnit.Meter => dto.Value,
            LengthUnit.Inch => UnitsNet.Length.FromInches(dto.Value).Meters,
            LengthUnit.Foot => UnitsNet.Length.FromFeet(dto.Value).Meters,
            _ => throw new ArgumentOutOfRangeException(nameof(dto.Unit), dto.Unit, null)
        };

        var length = LengthReflection.FromMeters(valueInMeters);

        return new HeightRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            length,
            BuildManualEntryMetadata(recordId)
        );
    }

    public static ActiveCaloriesBurnedRecord ToActiveCaloriesBurnedRecord(this ActiveCaloriesBurnedWriteData dto, string? recordId = null)
    {
        var valueInKilocalories = dto.Unit switch
        {
            EnergyUnit.Kilocalorie => dto.Energy,
            EnergyUnit.Kilojoule => UnitsNet.Energy.FromKilojoules(dto.Energy).Kilocalories,
            _ => throw new ArgumentOutOfRangeException(nameof(dto.Unit), dto.Unit, null)
        };

        var offset = ZoneOffsetExtensions.GetCurrent();
        var energy = EnergyReflection.FromKilocalories(valueInKilocalories);

        return new ActiveCaloriesBurnedRecord(
            dto.StartTime.ToJavaInstant()!,
            offset,
            dto.EndTime.ToJavaInstant()!,
            offset,
            energy,
            BuildManualEntryMetadata(recordId)
        );
    }

    public static HeartRateRecord ToHeartRateRecord(this HeartRateWriteData dto, string? recordId = null)
    {
        var offset = ZoneOffsetExtensions.GetCurrent();

        // A Java list, so that each sample can be disposed once it is in the list: see ToHeartRateDto.
        using var samples = new JavaList<HeartRateRecord.Sample>();
        foreach (var sample in dto.Samples.OrderBy(x => x.Timestamp))
        {
            using var time = sample.Timestamp.ToJavaInstant();
            using var nativeSample = new HeartRateRecord.Sample(time, (long)sample.BeatsPerMinute);
            samples.Add(nativeSample);
        }

        return new HeartRateRecord(
            dto.StartTime.ToJavaInstant(),
            offset,
            dto.EndTime.ToJavaInstant(),
            offset,
            samples,
            BuildManualEntryMetadata(recordId)
        );
    }

    public static BodyFatRecord ToBodyFatRecord(this BodyFatWriteData dto, string? recordId = null)
    {
        return new BodyFatRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            new Percentage(dto.Percentage),
            BuildManualEntryMetadata(recordId)
        );
    }

    public static Vo2MaxRecord ToVo2MaxRecord(this Vo2MaxWriteData dto, string? recordId = null)
    {
        const int measurementMethodOther = 0;

        return new Vo2MaxRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            BuildManualEntryMetadata(recordId),
            dto.Value,
            measurementMethodOther
        );
    }

    public static RestingHeartRateRecord ToRestingHeartRateRecord(this RestingHeartRateWriteData dto, string? recordId = null)
    {
        return new RestingHeartRateRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            (long)Math.Round(dto.BeatsPerMinute, MidpointRounding.AwayFromZero),
            BuildManualEntryMetadata(recordId)
        );
    }

    public static HeartRateVariabilityRmssdRecord ToHeartRateVariabilityRmssdRecord(this HeartRateVariabilityRmssdWriteData dto, string? recordId = null)
    {
        return new HeartRateVariabilityRmssdRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            dto.Milliseconds,
            BuildManualEntryMetadata(recordId)
        );
    }

    public static OxygenSaturationRecord ToOxygenSaturationRecord(this OxygenSaturationWriteData dto, string? recordId = null)
    {
        return new OxygenSaturationRecord(
            dto.Timestamp.ToJavaInstant()!,
            ZoneOffsetExtensions.GetCurrent(),
            new Percentage(dto.Percentage),
            BuildManualEntryMetadata(recordId)
        );
    }

    public static HydrationRecord ToHydrationRecord(this HydrationWriteData dto, string? recordId = null)
    {
        var offset = ZoneOffsetExtensions.GetCurrent();

        return new HydrationRecord(
            dto.StartTime.ToJavaInstant()!,
            offset,
            dto.EndTime.ToJavaInstant()!,
            offset,
            Volume.InvokeLiters(dto.Volume),
            BuildManualEntryMetadata(recordId)
        );
    }

    public static MindfulnessSessionRecord ToMindfulnessSessionRecord(this MindfulnessSessionWriteData dto, string? recordId = null)
    {
        var offset = ZoneOffsetExtensions.GetCurrent();

        return new MindfulnessSessionRecord(
            dto.StartTime.ToJavaInstant()!,
            offset,
            dto.EndTime.ToJavaInstant()!,
            offset,
            BuildManualEntryMetadata(recordId),
            ToAndroidMindfulnessSessionType(dto.SessionType),
            dto.Title,
            dto.Notes
        );
    }

    private static int ToAndroidMindfulnessSessionType(MindfulnessSessionType? mindfulnessSessionType)
    {
        return mindfulnessSessionType switch
        {
            MindfulnessSessionType.Meditation => MindfulnessSessionRecord.MindfulnessSessionTypeMeditation,
            MindfulnessSessionType.Breathing => MindfulnessSessionRecord.MindfulnessSessionTypeBreathing,
            MindfulnessSessionType.Music => MindfulnessSessionRecord.MindfulnessSessionTypeMusic,
            MindfulnessSessionType.Movement => MindfulnessSessionRecord.MindfulnessSessionTypeMovement,
            MindfulnessSessionType.Unguided => MindfulnessSessionRecord.MindfulnessSessionTypeUnguided,
            _ => MindfulnessSessionRecord.MindfulnessSessionTypeUnknown
        };
    }

    public static SleepSessionRecord ToSleepSessionRecord(this SleepSessionWriteData dto, string? recordId = null)
    {
        var offset = ZoneOffsetExtensions.GetCurrent();
        var stages = dto.Stages.Select(x => new SleepSessionRecord.Stage(
            x.StartTime.ToJavaInstant()!,
            x.EndTime.ToJavaInstant()!,
            ToAndroidSleepStage(x.Type)));

        return new SleepSessionRecord(
            dto.StartTime.ToJavaInstant()!,
            offset,
            dto.EndTime.ToJavaInstant()!,
            offset,
            BuildManualEntryMetadata(recordId),
            dto.Title,
            dto.Notes,
            stages.ToList()
        );
    }

    private static int ToAndroidSleepStage(SleepStageType type)
    {
        return type switch
        {
            SleepStageType.Awake => SleepSessionRecord.StageTypeAwake,
            SleepStageType.AwakeInBed => SleepSessionRecord.StageTypeAwakeInBed,
            SleepStageType.OutOfBed => SleepSessionRecord.StageTypeOutOfBed,
            SleepStageType.Sleeping => SleepSessionRecord.StageTypeSleeping,
            SleepStageType.Light => SleepSessionRecord.StageTypeLight,
            SleepStageType.Deep => SleepSessionRecord.StageTypeDeep,
            SleepStageType.Rem => SleepSessionRecord.StageTypeRem,
            _ => SleepSessionRecord.StageTypeUnknown
        };
    }
}
