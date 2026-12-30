namespace Kebechet.Types.Health.Enums;

/// <summary>
/// Types of health data that can be read from or written to the health data store.
/// iOS: https://developer.apple.com/documentation/healthkit/hkquantitytypeidentifier
/// Android: https://developer.android.com/health-and-fitness/guides/health-connect/plan/data-types#permissions
/// Flutter: https://pub.dev/packages/health#data-types
/// </summary>
public enum HealthDataType
{
#pragma warning disable CS1591
    ActiveCaloriesBurned,
    ActivityRings, // Note: only on iOS, and only to read
    BasalBodyTemperature,
    BasalMetabolicRate,
    BloodGlucose,
    BloodPressure, // Note: split to 2 types (diastolic, systolic) on iOS - handled in platform code
    BodyFat,
    BodyTemperature,
    //BodyWaterMass, //not on iOS
    //BoneMass, //not on iOS
    //CervicalMucus,
    //CyclingPedalingCadence,
    Distance, // Note: only the permission for a workout's distance on Android; not on iOS, which has it split to several types
    //ElevationGained,
    ExerciseSession,
    //FloorsClimbed,
    HeartRate,
    HeartRateVariabilityRmssd, // Note: not on iOS, which stores SDNN, a different statistic
    HeartRateVariabilitySdnn, // Note: not on Android, which stores RMSSD
    Height,
    Hydration,
    //IntermenstrualBleeding,
    LeanBodyMass,
    //MenstruationFlow,
    //MenstruationPeriod,
    MindfulnessSession, // Note: not on every Android device, see HealthConnectFeatures.FEATURE_MINDFULNESS_SESSION
    //Nutrition,
    //OvulationTest,
    OxygenSaturation,
    //PlannedExercise, // couldnt find corrent using in AndroidX binding - probably old one
    //Power,
    RespiratoryRate,
    RestingHeartRate,
    //SexualActivity,
    //SkinTemperature, // couldnt find corrent using in AndroidX binding - probably old one
    SleepSession,
    //Speed,
    StateOfMind, // Note: only on iOS 18+
    //StepsCadence,
    Steps,
    //TotalCaloriesBurned,
    Vo2Max,
    Weight,
    //WheelchairPushes
    WorkoutEffort, // Note: only on iOS 18+
#pragma warning restore CS1591
}
