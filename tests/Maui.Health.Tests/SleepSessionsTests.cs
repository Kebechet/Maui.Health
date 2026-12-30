using Kebechet.Types.Health.Enums;
using Kebechet.Types.Health.HealthKit;
using Kebechet.Types.Health.Models.Metrics;
using Kebechet.Types.Health.Models.Metrics.Write;
using Xunit;

namespace Maui.Health.Tests;

public class SleepSessionsTests
{
    private static readonly DateTimeOffset _bedtime = new(2026, 12, 29, 22, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Group_SamplesWithinAnHour_AreOneSession()
    {
        var sessions = SleepSessions.Group([Sample("b", 150, 300), Sample("a", 0, 90)]);

        var session = Assert.Single(sessions);
        Assert.Equal(["a", "b"], session.Select(x => x.Id));
    }

    [Fact]
    public void Group_SamplesMoreThanAnHourApart_AreTwoSessions()
    {
        var sessions = SleepSessions.Group([Sample("a", 0, 90), Sample("b", 151, 300)]);

        Assert.Equal(["a", "b"], sessions.Select(x => x.Single().Id));
    }

    [Fact]
    public void Group_TimeInBed_BridgesTheGapBetweenItsStages()
    {
        var sessions = SleepSessions.Group(
        [
            Sample("bed", 0, 480, SleepStageType.Unknown),
            Sample("first", 10, 60),
            Sample("second", 300, 400),
            Sample("later", 530, 560)
        ]);

        var session = Assert.Single(sessions);
        Assert.Equal(["bed", "first", "second", "later"], session.Select(x => x.Id));
    }

    [Fact]
    public void Group_SamplesOfTwoSources_StayApart()
    {
        var sessions = SleepSessions.Group([Sample("phone", 0, 480, SleepStageType.Unknown, source: "phone"), Sample("watch", 10, 470, source: "watch")]);

        Assert.Equal(["phone", "watch"], sessions.Select(x => x.Single().Id));
    }

    [Fact]
    public void Group_TwoOwnNapsShortlyAfterEachOther_StayApart()
    {
        var sessions = SleepSessions.Group([Sample("a", 0, 20, sessionId: "1"), Sample("b", 25, 40, sessionId: "2")]);

        Assert.Equal(["a", "b"], sessions.Select(x => x.Single().Id));
    }

    [Fact]
    public void Group_OwnSessionWithALongGap_StaysWhole()
    {
        var sessions = SleepSessions.Group([Sample("a", 0, 20, sessionId: "1"), Sample("b", 200, 240, sessionId: "1")]);

        Assert.Equal(2, Assert.Single(sessions).Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Group_TimeInBedAndStageWithTheSameStart_BeginsWithTheTimeInBed(bool isTimeInBedFirst)
    {
        var timeInBed = Sample("z", 0, 480, SleepStageType.Unknown);
        var stage = Sample("a", 0, 60);

        var sessions = SleepSessions.Group(isTimeInBedFirst ? [timeInBed, stage] : [stage, timeInBed]);

        Assert.Equal("z", Assert.Single(sessions)[0].Id);
    }

    [Fact]
    public void ToStages_TimeInBed_FillsOnlyWhatNoStageCovers()
    {
        var stages = SleepSessions.ToStages(
        [
            Sample("bed", 0, 100, SleepStageType.Unknown),
            Sample("light", 10, 40, SleepStageType.Light),
            Sample("deep", 40, 70, SleepStageType.Deep),
            Sample("rem", 80, 90, SleepStageType.Rem)
        ]);

        Assert.Equal(["0-10 Unknown", "10-40 Light", "40-70 Deep", "70-80 Unknown", "80-90 Rem", "90-100 Unknown"], stages.Select(Describe));
    }

    [Fact]
    public void ToStages_KnownStage_CountsBeforeSleepWithoutAStage()
    {
        var stages = SleepSessions.ToStages([Sample("asleep", 0, 60, SleepStageType.Sleeping), Sample("awake", 20, 30, SleepStageType.Awake)]);

        Assert.Equal(["0-20 Sleeping", "20-30 Awake", "30-60 Sleeping"], stages.Select(Describe));
    }

    [Fact]
    public void ToStages_TwoKnownStagesThatOverlap_DoNotOverlapAnyMore()
    {
        var stages = SleepSessions.ToStages([Sample("light", 0, 40, SleepStageType.Light), Sample("deep", 30, 60, SleepStageType.Deep)]);

        Assert.Equal(["0-40 Light", "40-60 Deep"], stages.Select(Describe));
    }

    [Fact]
    public void ToStages_SampleWithoutADuration_IsNoStage()
    {
        Assert.Empty(SleepSessions.ToStages([Sample("a", 0, 0)]));
    }

    [Fact]
    public void ToParts_Session_BecomesTheTimeInBedAndItsStages()
    {
        var parts = SleepSessions.ToParts(Session(100, Stage(10, 40, SleepStageType.Light), Stage(40, 60, SleepStageType.AwakeInBed)));

        Assert.Equal(["0-100 Unknown", "10-40 Light", "40-60 Awake"], parts.Select(Describe));
    }

    [Fact]
    public void ToParts_TimeOutOfBed_IsAwakeAndNotInBed()
    {
        var parts = SleepSessions.ToParts(Session(100, Stage(40, 60, SleepStageType.OutOfBed)));

        Assert.Equal(["0-40 Unknown", "40-60 Awake", "60-100 Unknown"], parts.Select(Describe));
    }

    [Fact]
    public void ToParts_StageThatBeginsWithTheSession_ComesAfterTheTimeInBed()
    {
        var parts = SleepSessions.ToParts(Session(100, Stage(0, 40, SleepStageType.Light)));

        Assert.Equal(["0-100 Unknown", "0-40 Light"], parts.Select(Describe));
    }

    [Fact]
    public void ToParts_WithoutStages_IsTheTimeInBed()
    {
        Assert.Equal(["0-100 Unknown"], SleepSessions.ToParts(Session(100)).Select(Describe));
    }

    [Fact]
    public void ToParts_ReadBack_GivesTheSameStages()
    {
        var session = Session(100, Stage(0, 30, SleepStageType.Light), Stage(30, 70, SleepStageType.Deep), Stage(70, 100, SleepStageType.Rem));

        var samples = SleepSessions.ToParts(session).Select((x, i) => new SleepSample { Id = $"{i}", SessionId = "1", StartTime = x.StartTime, EndTime = x.EndTime, Type = x.Type });
        var stages = SleepSessions.ToStages(SleepSessions.Group(samples).Single());

        Assert.Equal(session.Stages.Select(Describe), stages.Select(Describe));
    }

    [Fact]
    public void ToParts_StagesThatOverlap_AreRefused()
    {
        Assert.Throws<ArgumentException>(() => SleepSessions.ToParts(Session(100, Stage(0, 50, SleepStageType.Light), Stage(40, 60, SleepStageType.Deep))));
    }

    [Theory]
    [InlineData(-10, 20)]
    [InlineData(90, 110)]
    [InlineData(30, 30)]
    public void ToParts_StageOutsideOfTheSessionOrWithoutADuration_IsRefused(int start, int end)
    {
        Assert.Throws<ArgumentException>(() => SleepSessions.ToParts(Session(100, Stage(start, end, SleepStageType.Light))));
    }

    [Fact]
    public void ToParts_SessionWithoutADuration_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => SleepSessions.ToParts(Session(0)));
    }

    private static SleepSample Sample(string id, int start, int end, SleepStageType type = SleepStageType.Light, string? source = "app", string? sessionId = null)
    {
        return new SleepSample
        {
            Id = id,
            Source = source,
            SessionId = sessionId,
            StartTime = _bedtime.AddMinutes(start),
            EndTime = _bedtime.AddMinutes(end),
            Type = type
        };
    }

    private static SleepSessionWriteData Session(int end, params SleepStage[] stages)
    {
        return new SleepSessionWriteData { StartTime = _bedtime, EndTime = _bedtime.AddMinutes(end), Stages = stages };
    }

    private static SleepStage Stage(int start, int end, SleepStageType type)
    {
        return new SleepStage { StartTime = _bedtime.AddMinutes(start), EndTime = _bedtime.AddMinutes(end), Type = type };
    }

    private static string Describe(SleepStage stage)
    {
        return $"{(stage.StartTime - _bedtime).TotalMinutes}-{(stage.EndTime - _bedtime).TotalMinutes} {stage.Type}";
    }
}
