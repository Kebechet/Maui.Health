using HealthKit;
using Kebechet.Types.Health.Enums;

namespace Maui.Health.Platforms.iOS.Extensions;

internal static class HealthDataTypeExtensions
{
    /// <summary>
    /// The type of the samples that hold the data. Throws for a data type HealthKit has no counterpart for; use
    /// <see cref="ToHKSampleTypeOrNull"/> where such a type can arrive, as in a permission request.
    /// </summary>
    internal static HKSampleType ToHKSampleType(this HealthDataType healthDataType)
    {
        return healthDataType.ToHKSampleTypeOrNull()
            ?? throw new ArgumentOutOfRangeException(nameof(healthDataType), healthDataType, null);
    }

    /// <returns>The type of the samples, or null for a data type HealthKit has no counterpart for.</returns>
    internal static HKSampleType? ToHKSampleTypeOrNull(this HealthDataType healthDataType)
    {
        if (healthDataType == HealthDataType.MindfulnessSession)
        {
            return HKCategoryType.Create(HKCategoryTypeIdentifier.MindfulSession);
        }

        if (healthDataType == HealthDataType.SleepSession)
        {
            return HKCategoryType.Create(HKCategoryTypeIdentifier.SleepAnalysis);
        }

        if (healthDataType == HealthDataType.StateOfMind && OperatingSystem.IsIOSVersionAtLeast(18))
        {
            return HKObjectType.StateOfMindType;
        }

        var quantityTypeIdentifier = healthDataType.ToHKQuantityTypeIdentifierOrNull();
        if (quantityTypeIdentifier is null)
        {
            return null;
        }

        return HKQuantityType.Create(quantityTypeIdentifier.Value);
    }

    /// <summary>
    /// For the call sites that only take a number, such as an aggregate. Throws for a data type HealthKit has no
    /// quantity for, which includes one that it stores as a category.
    /// </summary>
    internal static HKQuantityTypeIdentifier ToHKQuantityTypeIdentifier(this HealthDataType healthDataType)
    {
        var typeIdentifier = healthDataType.ToHKQuantityTypeIdentifierOrNull();
        if (typeIdentifier is null)
        {
            throw new ArgumentOutOfRangeException(nameof(healthDataType), healthDataType, null);
        }

        return typeIdentifier.Value;
    }

    /// <returns>The HealthKit identifier, or null for a data type HealthKit has no quantity for.</returns>
    internal static HKQuantityTypeIdentifier? ToHKQuantityTypeIdentifierOrNull(this HealthDataType healthDataType)
    {
        HKQuantityTypeIdentifier? typeIdentifier = healthDataType switch
        {
            HealthDataType.ActiveCaloriesBurned => HKQuantityTypeIdentifier.ActiveEnergyBurned,
            HealthDataType.BasalBodyTemperature => HKQuantityTypeIdentifier.BasalBodyTemperature,
            HealthDataType.BasalMetabolicRate => HKQuantityTypeIdentifier.BasalEnergyBurned,
            HealthDataType.BloodGlucose => HKQuantityTypeIdentifier.BloodGlucose,
            //HealthDataType.BloodPressure => HKQuantityTypeIdentifier.BloodPressureSystolic, // Also need Diastolic - handled separately
            HealthDataType.BodyFat => HKQuantityTypeIdentifier.BodyFatPercentage,
            HealthDataType.BodyTemperature => HKQuantityTypeIdentifier.BodyTemperature,
            //HealthDataType.BodyWaterMass => HKQuantityTypeIdentifier.wate,//not on iOS
            //HealthDataType.BoneMass => HKQuantityTypeIdentifier.bone,//not on iOS
            //HealthDataType.CervicalMucus => ,//a category type on iOS: cervicalMucusQuality
            //HealthDataType.CyclingPedalingCadence => HKQuantityTypeIdentifier.CyclingCadence,//only iOS17+
            //HealthDataType.Distance => HKQuantityTypeIdentifier.distance,//iOS has it split to several types, and a workout needs none of them for its distance
            //HealthDataType.ElevationGained => HKQuantityTypeIdentifier.ele,//not on iOS
            HealthDataType.ExerciseSession => HKQuantityTypeIdentifier.AppleExerciseTime,
            //HealthDataType.FloorsClimbed => HKQuantityTypeIdentifier.FlightsClimbed,
            HealthDataType.HeartRate => HKQuantityTypeIdentifier.HeartRate,
            //HealthDataType.HeartRateVariabilityRmssd => ,//not on iOS, which stores SDNN, a different statistic: https://developer.apple.com/documentation/healthkit/hkquantitytypeidentifier/heartratevariabilitysdnn
            HealthDataType.HeartRateVariabilitySdnn => HKQuantityTypeIdentifier.HeartRateVariabilitySdnn,
            HealthDataType.WorkoutEffort when OperatingSystem.IsIOSVersionAtLeast(18) => HKQuantityTypeIdentifier.WorkoutEffortScore,
            HealthDataType.Height => HKQuantityTypeIdentifier.Height,
            HealthDataType.Hydration => HKQuantityTypeIdentifier.DietaryWater,
            //HealthDataType.IntermenstrualBleeding => ,//a category type on iOS: intermenstrualBleeding
            HealthDataType.LeanBodyMass => HKQuantityTypeIdentifier.LeanBodyMass,
            //HealthDataType.MenstruationFlow => ,//a category type on iOS: menstrualFlow
            //HealthDataType.MenstruationPeriod => HKQuantityTypeIdentifier.,//not on iOS
            //HealthDataType.MindfulnessSession => ,//a category type on iOS, see ToHKSampleTypeOrNull
            //HealthDataType.Nutrition => ,//iOS has it split to one type per nutrient
            //HealthDataType.OvulationTest => ,//a category type on iOS: ovulationTestResult
            HealthDataType.OxygenSaturation => HKQuantityTypeIdentifier.OxygenSaturation,
            //HealthDataType.PlannedExercise => HKQuantityTypeIdentifier.,
            //HealthDataType.Power => HKQuantityTypeIdentifier.powe,//ios has it split
            HealthDataType.RespiratoryRate => HKQuantityTypeIdentifier.RespiratoryRate,
            HealthDataType.RestingHeartRate => HKQuantityTypeIdentifier.RestingHeartRate,
            //HealthDataType.SexualActivity => ,//a category type on iOS: sexualActivity
            //HealthDataType.SkinTemperature => HKQuantityTypeIdentifier.,//not on iOS
            //HealthDataType.SleepSession => ,//a category type on iOS, see ToHKSampleTypeOrNull
            //HealthDataType.Speed => HKQuantityTypeIdentifier.speed,//ios has it split
            //HealthDataType.StepsCadence => HKQuantityTypeIdentifier.cade,//not on iOS
            HealthDataType.Steps => HKQuantityTypeIdentifier.StepCount,
            //HealthDataType.TotalCaloriesBurned => HKQuantityTypeIdentifier.burn,//not on iOS
            HealthDataType.Vo2Max => HKQuantityTypeIdentifier.VO2Max,
            HealthDataType.Weight => HKQuantityTypeIdentifier.BodyMass,
            //HealthDataType.WheelchairPushes => HKQuantityTypeIdentifier.PushCount,
            _ => null
        };

        return typeIdentifier;
    }
}
