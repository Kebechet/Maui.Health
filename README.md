[!["Buy Me A Coffee"](https://www.buymeacoffee.com/assets/img/custom_images/orange_img.png)](https://www.buymeacoffee.com/kebechet)

# Maui.Health
[![NuGet Version](https://img.shields.io/nuget/v/Kebechet.Maui.Health)](https://www.nuget.org/packages/Kebechet.Maui.Health)
![NuGet Downloads](https://img.shields.io/nuget/dt/Kebechet.Maui.Health)
![Last updated (main)](https://img.shields.io/github/last-commit/Kebechet/Maui.Health/main?label=last%20updated)
[![Twitter](https://img.shields.io/twitter/url/https/twitter.com/samuel_sidor.svg?style=social&label=Follow%20samuel_sidor)](https://x.com/samuel_sidor)

> 💼 **Need a developer for a Blazor or .NET MAUI Blazor Hybrid app?** I wrote this package and contribute to .NET MAUI. [Contact me →](https://www.linkedin.com/in/samuel-sidor/)

Abstraction around `Android Health Connect` and `iOS HealthKit` with unified API

Feel free to contribute ❤️

## Features
- **Cross-Platform**: Works with Android Health Connect and iOS HealthKit
- **Generic API**: Use `GetHealthDataAsync<TDto>()` for type-safe health data retrieval
- **Unified DTOs**: Platform-agnostic data transfer objects with common properties
- **Time Range Support**: Duration-based metrics implement `IHealthTimeRange` interface
- **Write/delete**: Possibility to write/delete any health record or activity to/from Android Health/iOS HealthKit
- **Aggregate**: Platform-native aggregation (sum, average) with cross-source deduplication
- **Aggregate by interval**: Bucketed aggregation (daily, hourly) using native APIs
- **Differential sync**: Track changes (upserts/deletions) since a token for efficient data synchronization
- **Duplication detection**: If you write activity under your app to the ios/android health and at same time you start activity on watch/phone natively. You have possibility to detect these workouts and synchronize it as you need.

## Platform Support & Health Data Mapping

| Health Data Type | Android Health Connect | iOS HealthKit | Wrapper Implementation |
|-----------------|------------------------|---------------|----------------------|
| **Steps** | ✅ StepsRecord | ✅ StepCount | ✅ [`StepsDto`](src/Maui.Health/Models/Metrics/StepsDto.cs) |
| **Weight** | ✅ WeightRecord | ✅ BodyMass | ✅ [`WeightDto`](src/Maui.Health/Models/Metrics/WeightDto.cs) |
| **Height** | ✅ HeightRecord | ✅ Height | ✅ [`HeightDto`](src/Maui.Health/Models/Metrics/HeightDto.cs) |
| **Heart Rate** | ✅ HeartRateRecord | ✅ HeartRate | ✅ [`HeartRateDto`](src/Maui.Health/Models/Metrics/HeartRateDto.cs) |
| **Active Calories** | ✅ ActiveCaloriesBurnedRecord | ✅ ActiveEnergyBurned | ✅ [`ActiveCaloriesBurnedDto`](src/Maui.Health/Models/Metrics/ActiveCaloriesBurnedDto.cs) |
| **Distance** | ✅ DistanceRecord | Split into several types | Only written, as part of a [`WorkoutDto`](src/Maui.Health/Models/Metrics/WorkoutDto.cs) |
| **Exercise Session** | ✅ ExerciseSessionRecord | ✅ Workout | ✅ [`WorkoutDto`](src/Maui.Health/Models/Metrics/WorkoutDto.cs) |
| **Blood Glucose** | ✅ BloodGlucoseRecord | ✅ BloodGlucose | ❌ N/A |
| **Body Temperature** | ✅ BodyTemperatureRecord | ✅ BodyTemperature | ❌ N/A |
| **Oxygen Saturation** | ✅ OxygenSaturationRecord | ✅ OxygenSaturation | ✅ [`OxygenSaturationDto`](src/Types.Health/Models/Metrics/OxygenSaturationDto.cs) |
| **Respiratory Rate** | ✅ RespiratoryRateRecord | ✅ RespiratoryRate | ❌ N/A |
| **Basal Metabolic Rate** | ✅ BasalMetabolicRateRecord | ✅ BasalEnergyBurned | ❌ N/A |
| **Body Fat** | ✅ BodyFatRecord | ✅ BodyFatPercentage | ✅ [`BodyFatDto`](src/Maui.Health/Models/Metrics/BodyFatDto.cs) |
| **Lean Body Mass** | ✅ LeanBodyMassRecord | ✅ LeanBodyMass | ❌ N/A |
| **Hydration** | ✅ HydrationRecord | ✅ DietaryWater | ✅ [`HydrationDto`](src/Types.Health/Models/Metrics/HydrationDto.cs) |
| **Mindfulness Session** | ✅ MindfulnessSessionRecord, only on devices with a newer Health Connect | ✅ MindfulSession | ✅ [`MindfulnessSessionDto`](src/Types.Health/Models/Metrics/MindfulnessSessionDto.cs) |
| **Sleep Session** | ✅ SleepSessionRecord | ✅ SleepAnalysis, with its samples put together to sessions | ✅ [`SleepSessionDto`](src/Types.Health/Models/Metrics/SleepSessionDto.cs) |
| **VO2 Max** | ✅ Vo2MaxRecord | ✅ VO2Max | ✅ [`Vo2MaxDto`](src/Maui.Health/Models/Metrics/Vo2MaxDto.cs) |
| **Resting Heart Rate** | ✅ RestingHeartRateRecord | ✅ RestingHeartRate | ✅ [`RestingHeartRateDto`](src/Types.Health/Models/Metrics/RestingHeartRateDto.cs) |
| **Heart Rate Variability** (RMSSD) | ✅ HeartRateVariabilityRmssdRecord | ❌ N/A | ✅ [`HeartRateVariabilityRmssdDto`](src/Types.Health/Models/Metrics/HeartRateVariabilityRmssdDto.cs) |
| **Heart Rate Variability** (SDNN, another statistic, not comparable) | ❌ N/A | ✅ HeartRateVariabilitySdnn | ✅ [`HeartRateVariabilitySdnnDto`](src/Types.Health/Models/Metrics/HeartRateVariabilitySdnnDto.cs) |
| **State of Mind** | ❌ N/A | ✅ StateOfMind (iOS 18+) | ✅ [`StateOfMindDto`](src/Types.Health/Models/Metrics/StateOfMindDto.cs) |
| **Activity Rings** | ❌ N/A | ✅ ActivitySummary, which no app can write | ✅ [`ActivityRingsDto`](src/Types.Health/Models/Metrics/ActivityRingsDto.cs) |
| **Workout Effort** | ❌ N/A | ✅ WorkoutEffortScore (iOS 18+) | ✅ [`WorkoutEffortDto`](src/Types.Health/Models/Metrics/WorkoutEffortDto.cs) |
| **Blood Pressure** | ✅ BloodPressureRecord | ✅ Split into Systolic/Diastolic | 🚧 WIP (commented out) |

A device can lack a type, because its platform never had it or because its Health Connect is too old for it. That is not
the same as no data: a read, write or update of such a type fails with `DataTypeNotSupported`, without asking the user
for anything, and the status of its permission is `Unavailable`.

## Kebechet.Types.Health

The DTOs, enums and result types (`WorkoutDto`, `HeartRateDto`, `ActivityType`, `WorkoutSession`...) also ship
without MAUI, in [Kebechet.Types.Health](https://www.nuget.org/packages/Kebechet.Types.Health). Reference it from
code that your MAUI app shares with an app that isn't one, such as a watch app or a backend. A MAUI app doesn't
need it directly, because `Kebechet.Maui.Health` references it. The types live in the `Kebechet.Types.Health.*`
namespaces (`Kebechet.Types.Health.Models`, `.Enums`...).

## Usage

### 1. Registration
Register the health service in your `MauiProgram.cs`:
```csharp
builder.Services.AddHealth();
```

Then setup all [Android and iOS necessities](https://github.com/Kebechet/Maui.Health/commit/139e69fade83f9133044910e47ad530f040b8021).
- Android (4) [docs](https://developer.android.com/jetpack/androidx/releases/health-connect), [docs2](https://learn.microsoft.com/en-us/dotnet/api/healthkit?view=xamarin-ios-sdk-12)
    - in Google Play console give [Health permissions to the app](https://support.google.com/googleplay/android-developer/answer/14738291?hl=en)
    - for successful app approval your Policy page must contain `Health data collection and use`, `Data retention policy`
    - change of `AndroidManifest.xml` + new activity showing [privacy policy](https://developer.android.com/health-and-fitness/guides/health-connect/develop/get-started#show-privacy-policy)
    - add `<queries>` element to `AndroidManifest.xml` (inside `<manifest>`, outside `<application>`):
      ```xml
      <queries>
          <package android:name="com.google.android.apps.healthdata" />
      </queries>
      ```
      This is required on Android 11–13 due to [package visibility filtering](https://developer.android.com/training/package-visibility). Without it, `getSdkStatus()` cannot detect Health Connect even when it's installed, causing permission requests to silently fail. On Android 14+ Health Connect is a system service so this isn't strictly needed, but it does no harm.
    - change of min. Android version to v26
    - reading while the app is **not in the foreground** needs one more permission, which this library
      deliberately does not declare — permissions are the consuming app's to own, and Google Play holds
      the app accountable for them:
      ```xml
      <uses-permission android:name="android.permission.health.READ_HEALTH_DATA_IN_BACKGROUND"/>
      ```
      Declaring it is not enough on its own: Health Connect permissions are granted at runtime, so also
      pass `canRequestBackgroundReadPermission: true` to `RequestPermissions`. The request is skipped
      automatically on devices whose Health Connect version does not support the feature. Without both
      halves, Health Connect refuses a read or aggregate that lands after the app leaves the foreground,
      and the library returns a failed result with
      `Error = ReadHealthDataError.BackgroundReadNotPermitted`; retry once the app is in the foreground. See
      [background reads](https://developer.android.com/health-and-fitness/guides/health-connect/develop/read-data#background-reads).
- iOS (3)  [docs](https://learn.microsoft.com/en-us/previous-versions/xamarin/ios/platform/healthkit), [docs2](https://developer.apple.com/documentation/healthkit)
    - generating new provisioning profile containing HealthKit permissions. These permissions are changed in [Identifiers](https://developer.apple.com/account/resources/identifiers/list)
    - adding `Entitlements.plist`
    - adjustment of `Info.plist`
      -  ⚠️ Beware, if your app already exists and targets various devices adding `UIRequiredDeviceCapabilities` with `healthkit` can get your [release rejected](https://developer.apple.com/library/archive/qa/qa1623/_index.html). For that reason I ommited adding this requirement and I just make sure that I check if the device is capable of using `healthkit`.


After you have everything setup correctly you can use `IHealthService` from DI container and call it's methods.
If you want an example there is a DemoApp project showing number of steps for Current day

### 2. Basic Usage

```csharp
public class HealthExampleService
{
    private readonly IHealthService _healthService;

    public HealthExampleService(IHealthService healthService)
    {
        _healthService = healthService;
    }

    public async Task<List<StepsDto>> GetTodaysStepsAsync()
    {
        if (!_healthService.IsSupported)
        {
            return [];
        }

        var timeRange = HealthTimeRange.FromDateTime(DateTime.Today, DateTime.Now);

        return await _healthService.GetHealthData<StepsDto>(timeRange);
    }
}
```

### 3. Working with Time Ranges

Duration-based metrics implement `IHealthTimeRange`:

```csharp
public async Task AnalyzeStepsData()
{
    var timeRange = HealthTimeRange.FromDateTime(DateTime.Today, DateTime.Now);
    var steps = await _healthService.GetHealthData<StepsDto>(timeRange);
    
    foreach (var stepRecord in steps)
    {
        // Common properties from BaseHealthMetricDto
        Console.WriteLine($"ID: {stepRecord.Id}");
        // DataOrigin is the stable bundle identifier (iOS) or package name (Android), or null
        // when the platform exposes no source metadata. Safe to compare against your own
        // bundle/package identifier to check ownership.
        Console.WriteLine($"Source: {stepRecord.DataOrigin ?? "<unknown>"}");
        Console.WriteLine($"Recorded: {stepRecord.Timestamp}");
        
        // Steps-specific data
        Console.WriteLine($"Steps: {stepRecord.Count}");
        
        // Time range data (IHealthTimeRange)
        Console.WriteLine($"Period: {stepRecord.StartTime} to {stepRecord.EndTime}");
        Console.WriteLine($"Duration: {stepRecord.Duration}");
        
        // Type-safe duration checking
        if (stepRecord is IHealthTimeRange timeRange)
        {
            Console.WriteLine($"This measurement lasted {timeRange.Duration.TotalMinutes} minutes");
        }
    }
}
```

### 4. Read Single Record

Fetch a specific health record by its platform-specific ID (Android: Health Connect metadata ID, iOS: HealthKit UUID):

```csharp
public async Task<StepsDto?> GetSpecificRecord(string recordId)
{
    return await _healthService.GetHealthRecord<StepsDto>(recordId);
}
```

> **Note:** This API is marked `[Experimental("MH001")]`. Suppress the warning with `#pragma warning disable MH001`.

### 5. Delete Health Records

Delete any health record by its platform-specific ID. You can only delete records created by your application:

```csharp
public async Task DeleteRecord(string recordId)
{
    var isDeleted = await _healthService.DeleteHealthData<StepsDto>(recordId);

    if (isDeleted)
    {
        Console.WriteLine("Record deleted successfully");
    }
}
```

> **Note:** This API is marked `[Experimental("MH002")]`. Suppress the warning with `#pragma warning disable MH002`.

### 6. Aggregated Health Data

Get deduplicated totals or averages using platform-native aggregation. This uses Android's `aggregate()` API and iOS's `HKStatisticsQuery`, which properly handle data from multiple health apps (e.g., Samsung Health + Google Fit):

```csharp
public async Task ShowTodaysSummary()
{
    var todayRange = HealthTimeRange.FromDateTime(DateTime.Today, DateTime.Now);

    // Cumulative types (steps, calories) return a sum
    var steps = await _healthService.GetAggregatedHealthData<StepsDto>(todayRange);
    if (steps is not null)
    {
        Console.WriteLine($"Total steps today: {steps.Value}");
    }

    // Discrete types (weight, heart rate) return an average
    var weight = await _healthService.GetAggregatedHealthData<WeightDto>(todayRange);
    if (weight is not null)
    {
        Console.WriteLine($"Average weight: {weight.Value} {weight.Unit}");
    }
}
```

> **Note:** This API is marked `[Experimental("MH003")]`. Suppress the warning with `#pragma warning disable MH003`.

By default an aggregated read first requests its read permission, which opens the permission screen when it is
missing. A read nobody asked for, such as an automatic sync, passes `shouldCheckPermissions: false`: a missing
permission then fails the read instead of showing UI. The same parameter exists on
`GetAggregatedHealthDataByInterval` and `GetAggregatedHealthDataByCalendarPeriod`.

### 7. Aggregated Health Data by Interval

Get aggregated data bucketed by time intervals - ideal for charts and day-by-day views. Uses Android's `aggregateGroupByDuration()` and iOS's `HKStatisticsCollectionQuery`:

```csharp
public async Task ShowWeeklySteps()
{
    var weekRange = HealthTimeRange.FromDateTime(
        DateTime.Today.AddDays(-6), DateTime.Now);

    var dailySteps = await _healthService.GetAggregatedHealthDataByInterval<StepsDto>(
        weekRange, TimeSpan.FromDays(1));

    foreach (var bucket in dailySteps)
    {
        Console.WriteLine($"{bucket.StartTime:ddd MMM dd}: {bucket.Value:N0} steps");
    }
}
```

> **Note:** This API is marked `[Experimental("MH004")]`. Suppress the warning with `#pragma warning disable MH004`.

### 8. Differential Sync (Change Tracking)

Track changes (upserts and deletions) to health data since a given point in time. Uses Android's `getChangesToken()`/`getChanges()` and iOS's `HKAnchoredObjectQuery`. Tokens expire after 30 days.

```csharp
public class HealthSyncService
{
    private readonly IHealthService _healthService;
    private string? _syncToken;

    // Call once to establish a baseline - captures the current state
    public async Task InitializeSync()
    {
        var dataTypes = new List<HealthDataType>
        {
            HealthDataType.Steps,
            HealthDataType.Weight,
            HealthDataType.ActiveCaloriesBurned
        };

        _syncToken = await _healthService.GetChangesToken(dataTypes);
        // Store _syncToken persistently (e.g., Preferences, database)
    }

    // Call periodically to get new changes since last sync
    public async Task SyncChanges()
    {
        if (_syncToken is null) return;

        var result = await _healthService.GetChanges(_syncToken);
        if (result is null) return;

        foreach (var change in result.Changes)
        {
            Console.WriteLine($"{change.Type}: {change.RecordId}");
        }

        // Update token for next call
        _syncToken = result.NextToken;

        // If more changes available, keep fetching
        if (result.HasMore)
        {
            await SyncChanges();
        }
    }
}
```

> **Note:** These APIs are marked `[Experimental("MH005")]` and `[Experimental("MH006")]`. Suppress with `#pragma warning disable MH005, MH006`.

### 9. Permission Handling

```csharp
public async Task RequestPermissions()
{
    var permissions = new List<HealthPermissionDto>
    {
        new() { HealthDataType = HealthDataType.Steps, PermissionType = PermissionType.Read },
        new() { HealthDataType = HealthDataType.Weight, PermissionType = PermissionType.Read },
        new() { HealthDataType = HealthDataType.Height, PermissionType = PermissionType.Read }
    };

    var result = await _healthService.RequestPermissions(permissions);

    if (result.IsSuccess)
    {
        Console.WriteLine("Permissions granted!");
    }
    else
    {
        Console.WriteLine($"Permission error: {result.Error}");
    }
}
```

The result reports every requested permission once the user has answered, so no second call is needed to see what
was granted:

- `PermissionStatuses`: the status of each requested read and write. On iOS every read is `Undisclosed`: Apple never
  tells whether read access was granted, and a refused read returns no data.
- `DeniedPermissions`: the requested data-type permissions that are still not granted. Only these fail the request.
- `FullHistoryReadStatus` / `BackgroundReadStatus` (Android): Health Connect asks for past-data and background access
  on a screen of its own. Refusing them does not fail the request; they are reported here instead.
- `IsPermissionScreenShown`: whether the platform showed its permission screen at all. Android shows the screen for a
  permission at most twice and iOS asks for each type once. Neither says which permissions its screen skipped, so a
  permission still denied may have been refused just now or may no longer be asked for. When the user wanted it,
  offer the platform's settings either way:

```csharp
var result = await _healthService.RequestPermissions(permissions);
if (result.DeniedPermissions.Any())
{
    // Explain why, then open Health Connect's settings, where the user opens "App permissions" (Android).
    _healthService.OpenPermissionSettings();
}
```

`GetPermissionStatuses` reads the same statuses without showing anything and never throws: when the platform cannot
answer (Health Connect unavailable, no current activity, a platform error) every permission comes back `Unavailable`.

Permission requests run one after another, so two parts of an app asking at the same time get one screen, not two.
The cancellation token stops the waiting and returns `RequestPermissionError.Cancelled`; a screen already showing
cannot be withdrawn, so it stays until the user answers, and the next request waits for that.

#### Handling Health Connect Updates (Android)

On Android devices with API < 34, Health Connect is a separate app that may need to be installed or updated. The library returns a specific error so you can show custom UI before opening the Play Store:

```csharp
public async Task RequestPermissionsWithUpdateHandling()
{
    var permissions = new List<HealthPermissionDto>
    {
        new() { HealthDataType = HealthDataType.Steps, PermissionType = PermissionType.Read }
    };

    var result = await _healthService.RequestPermissions(permissions);

    if (result.Error == RequestPermissionError.SdkUnavailableProviderUpdateRequired)
    {
        // Show your custom UI explaining the update requirement
        bool userConfirmed = await DisplayAlert(
            "Update Required",
            "Health Connect needs to be updated to use health features.",
            "Update", "Cancel");

        if (userConfirmed)
        {
            _healthService.OpenStorePageOfHealthProvider(); // Opens Play Store
        }
    }
}
```

### 10. Workout Management (IHealthWorkoutService)

The `Activity` property on `IHealthService` provides workout/exercise session management (`IHealthWorkoutService`) with support for real-time tracking, pause/resume functionality, and duplicate detection.

#### Reading Workouts

```csharp
public async Task<List<WorkoutDto>> GetTodaysWorkouts()
{
    var timeRange = HealthTimeRange.FromDateTime(DateTime.Today, DateTime.Now);
    var workouts = await _healthService.Activity.Read(timeRange);

    foreach (var workout in workouts)
    {
        Console.WriteLine($"{workout.ActivityType}: {workout.StartTime:HH:mm} - {workout.EndTime:HH:mm}");
        Console.WriteLine($"Duration: {workout.DurationSeconds / 60} minutes");
        Console.WriteLine($"Source: {workout.DataOrigin ?? "<unknown>"}");

        if (workout.EnergyBurned.HasValue)
            Console.WriteLine($"Calories: {workout.EnergyBurned:F0} kcal");
        if (workout.AverageHeartRate.HasValue)
            Console.WriteLine($"Avg HR: {workout.AverageHeartRate:F0} BPM");
    }

    return workouts;
}
```

#### Writing Workouts

```csharp
public async Task WriteCompletedWorkout()
{
    var workout = new WorkoutDto
    {
        Id = Guid.NewGuid().ToString(),
        DataOrigin = "com.companyname.MyApp", // Stable bundle identifier (iOS) / package name (Android). Ignored on write — platform stamps its own source.
        ActivityType = ActivityType.Running,
        Title = "Morning Run",
        StartTime = DateTimeOffset.Now.AddMinutes(-30),
        EndTime = DateTimeOffset.Now,
        EnergyBurned = 250,
        Distance = 5000, // meters
        Device = new DeviceDetail { DeviceType = "Watch", Manufacturer = "Samsung", Model = "SM-L310" } // leave it out for a workout that the user typed in
    };

    var result = await _healthService.Activity.Write(workout);
    if (!result.IsSuccess)
    {
        Console.WriteLine($"The workout wasn't written: {result.Error}");
    }
}
```

- `Write` asks for no permission and returns `PermissionDenied` without one, so it also works in the background. Request
  the write permission for `HealthDataType.ExerciseSession` beforehand.
- Writing a workout with the same `Id` again replaces the one before. That way a workout that a watch delivers twice is
  stored once.
- **Android** keeps the energy and the distance as records of their own. They are written along when the app may write
  `HealthDataType.ActiveCaloriesBurned` and `HealthDataType.Distance`, and `Delete` removes them again.
  `Activity.Read` doesn't return them. iOS has no `HealthDataType.Distance` and reports it as `Unavailable`, so request it
  only on Android.

#### Live Workout Session (Start/Pause/Resume/End)

Track workouts in real-time with pause/resume support:

```csharp
public class WorkoutTracker
{
    private readonly IHealthService _healthService;

    // Start a new workout session
    public async Task StartWorkout()
    {
        await _healthService.Activity.Start(
            ActivityType.Running,
            title: "Morning Run"
        );
    }

    // Pause the active session
    public async Task PauseWorkout()
    {
        await _healthService.Activity.Pause();
    }

    // Resume from pause
    public async Task ResumeWorkout()
    {
        await _healthService.Activity.Resume();
    }

    // End session and save to health store
    public async Task<WorkoutDto?> EndWorkout()
    {
        // Returns the completed workout saved to Health Connect/HealthKit
        return await _healthService.Activity.End();
    }

    // Check session status
    public async Task<bool> IsWorkoutRunning() => await _healthService.Activity.IsRunning();
    public async Task<bool> IsWorkoutPaused() => await _healthService.Activity.IsPaused();
}
```

#### A Workout on the Apple Watch, Live on the iPhone

From iOS 17 an iPhone app can show a workout while it runs on the watch, and pause, resume or end it. Your watch app shares it
with [`startMirroringToCompanionDevice`](https://developer.apple.com/documentation/healthkit/building-a-multidevice-workout-app).
Let the library wait for it as soon as the app starts, because iOS starts the app in the background for the workout:

```csharp
var app = builder.Build();
app.Services.GetRequiredService<IHealthService>().MirroredWorkouts.Listen();
return app;
```

```csharp
public sealed class WatchWorkoutViewModel : IDisposable
{
    private readonly IMirroredWorkoutService _mirroredWorkouts;
    private MirroredWorkout? _workout;

    public WatchWorkoutViewModel(IHealthService healthService)
    {
        _mirroredWorkouts = healthService.MirroredWorkouts;
        _mirroredWorkouts.Started += OnStarted;
        Show(_mirroredWorkouts.Current); // the workout may be older than the page
    }

    public void Pause() => _workout?.Pause();

    public void End() => _workout?.End(); // the watch saves the workout

    public void Dispose()
    {
        _mirroredWorkouts.Started -= OnStarted;
        Show(null);
    }

    private void OnStarted(object? sender, MirroredWorkout workout) => Show(workout);

    private void Show(MirroredWorkout? workout)
    {
        if (_workout is not null)
        {
            _workout.StateChanged -= OnStateChanged;
            _workout.DataReceived -= OnDataReceived;
            _workout.Disconnected -= OnDisconnected;
        }

        _workout = workout;

        if (_workout is not null)
        {
            _workout.StateChanged += OnStateChanged;
            _workout.DataReceived += OnDataReceived;
            _workout.Disconnected += OnDisconnected;
        }
    }

    private void OnStateChanged(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(Refresh);

    private void OnDataReceived(object? sender, byte[] data)
    {
        // Whatever your watch app sends, for example its heart rate as JSON.
    }

    private void OnDisconnected(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(Refresh);

    private void Refresh()
    {
    }
}
```

- The events come on a background thread.
- The app needs the write permission for `HealthDataType.ExerciseSession`.
- When the watch is out of reach, `Disconnected` is raised and the workout goes on there. Once it is back, `Started` is
  raised again with a new `MirroredWorkout`.
- Don't write the workout on the iPhone: the watch saves it, and it comes to the Health app by itself.
- On Android `IsSupported` is false and nothing happens: Wear OS has no such session.

#### Duplicate Detection

When users track workouts from both your app and a smartwatch, duplicates can occur. The `FindDuplicates` method identifies these by matching:
- Same activity type
- Different data sources (e.g., "MyApp" vs "Apple Watch")
- Start/end times within a configurable threshold

```csharp
public async Task DetectDuplicateWorkouts()
{
    var timeRange = HealthTimeRange.FromDateTime(DateTime.Today, DateTime.Now);
    var workouts = await _healthService.Activity.Read(timeRange);

    // Find duplicates with 5-minute threshold
    var duplicates = _healthService.Activity.FindDuplicates(
        workouts,
        dataOrigin: "com.companyname.MyApp",  // Your app's bundle identifier (iOS) / package name (Android)
        timeThresholdMinutes: 5               // Max time difference to consider as duplicate
    );

    foreach (var group in duplicates)
    {
        // Get the workout from your app
        var appWorkout = group.AppWorkout;

        // Get the workout from watch/other source
        var externalWorkout = group.ExternalWorkout;

        Console.WriteLine($"Duplicate found:");
        Console.WriteLine($"  App: {appWorkout?.DataOrigin} at {appWorkout?.StartTime:HH:mm}");
        Console.WriteLine($"  External: {externalWorkout?.DataOrigin} at {externalWorkout?.StartTime:HH:mm}");
        Console.WriteLine($"  Time diff: {group.StartTimeDifferenceMinutes:F1} minutes");

        // User can decide which to keep - typically keep the watch data
        // as it has more accurate heart rate and calorie data
        if (appWorkout != null)
        {
            await _healthService.Activity.Delete(appWorkout);
        }
    }
}
```

## Migrations

Upgrading to a new major version? Every migration has a guide of its own:

- [7.x to 8.0](migrations/7-to-8.md)
- [6.x to 7.0](migrations/6-to-7.md)

## Testing Tips

**iOS Simulator/Device:**
- If no health data exists, open the Health app
- Navigate to the desired metric (e.g., Steps)
- Tap "Add Data" in the top-right corner
- Manually add test data for development

**Android Emulator:**
- Install Google Health Connect app
- Add sample health data for testing
- Ensure proper permissions are granted

## Credits
- @aritchie - `https://github.com/shinyorg/Health`
- @0xc3u - `https://github.com/0xc3u/Plugin.Maui.Health`
- @EagleDelux - `https://github.com/EagleDelux/androidx.health-connect-demo-.net-maui`
- @b099l3 - `https://github.com/b099l3/ios-samples/tree/65a4ab1606cfd8beb518731075e4af526c4da4ad/ios8/Fit/Fit`

## Other Sources
- https://pub.dev/packages/health
- [Android Health Connect Documentation](https://developer.android.com/health-and-fitness/guides/health-connect)
- [iOS HealthKit Documentation](https://developer.apple.com/documentation/healthkit)
