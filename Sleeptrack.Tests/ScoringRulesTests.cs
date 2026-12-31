using Sleeptrack.Models;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests des règles de calcul des scores.</summary>
public class ScoringRulesTests
{
    [Theory]
    [InlineData(480, 40)]
    [InlineData(465, 40)]
    [InlineData(495, 40)]
    [InlineData(577.5, 20)]
    [InlineData(380, 19)]
    [InlineData(580, 19)]
    [InlineData(300, 0)]
    [InlineData(660, 0)]
    [InlineData(299, 0)]
    [InlineData(661, 0)]
    public void DurationScore_RespectsTargetToleranceAndOuterBoundary(double realMinutes, int expected)
    {
        Assert.Equal(expected, ScoringService.DurationScore(realMinutes, 8m));
    }

    [Fact]
    public void RealSleepMinutes_SubtractsSleepOnsetAndAwakenings()
    {
        var entry = CreateSleepEntry();
        entry.SleepOnsetMinutes = 20;
        entry.Awakenings = 3;

        Assert.Equal(445, ScoringService.RealSleepMinutes(entry));
    }

    [Fact]
    public void QualityScore_IsBoundedAndCombinesAllInputs()
    {
        var entry = CreateSleepEntry();

        Assert.Equal(30, ScoringService.QualityScore(entry, 480));
        Assert.InRange(ScoringService.QualityScore(entry, 600), 0, 30);

        entry.QualityRating = 1;
        entry.RefreshmentRating = 1;
        Assert.Equal(2, ScoringService.QualityScore(entry, -100));
    }

    [Fact]
    public void RoutineScore_ReturnsNeutralWhenFewerThanThreeNightsAreAvailable()
    {
        Assert.Equal(15, ScoringService.RoutineScore([CreateSleepEntry()]));
        Assert.Equal(15, ScoringService.RoutineScore([CreateSleepEntry(), CreateSleepEntry()]));
    }

    [Fact]
    public void RoutineScore_IsMaximumForIdenticalBedAndWakeTimes()
    {
        var nights = Enumerable.Range(0, 3).Select(_ => CreateSleepEntry()).ToArray();

        Assert.Equal(30, ScoringService.RoutineScore(nights));
    }

    [Fact]
    public void RoutineScore_TreatsBedtimesAroundMidnightAsClose()
    {
        SleepEntry[] nights =
        [
            CreateSleepEntry(new DateTime(2026, 1, 14, 23, 30, 0)),
            CreateSleepEntry(new DateTime(2026, 1, 15, 0, 30, 0)),
            CreateSleepEntry(new DateTime(2026, 1, 16, 0, 30, 0))
        ];

        Assert.Equal(23, ScoringService.RoutineScore(nights));
    }

    [Theory]
    [InlineData(95, "radieuse")]
    [InlineData(90, "radieuse")]
    [InlineData(80, "forme")]
    [InlineData(75, "forme")]
    [InlineData(65, "correcte")]
    [InlineData(50, "fatiguee")]
    [InlineData(20, "epuisee")]
    [InlineData(null, "accueil")]
    public void MascotStateFollowsTheDashboardThresholds(int? totalScore, string expected)
    {
        Assert.Equal(expected, new MascotService().GetState(totalScore).Id);
    }

    [Fact]
    public void HabitScoreIsOneHundredForTheBestHabits()
    {
        var habits = new HabitEntry
        {
            CaffeineLastTime = 6,
            AlcoholDrinks = 0,
            ScreenMinutesBeforeBed = 15,
            ExerciseMinutes = 30,
            StressLevel = 1
        };

        Assert.Equal(100, new HabitScoreService().Calculate(habits));
    }

    private static SleepEntry CreateSleepEntry(DateTime? bedTime = null)
    {
        var bedtime = bedTime ?? new DateTime(2026, 1, 14, 22, 0, 0);
        return new SleepEntry
        {
            Date = new DateOnly(2026, 1, 15),
            BedTime = bedtime,
            WakeTime = bedtime.Date.AddDays(1).AddHours(6),
            SleepOnsetMinutes = 0,
            Awakenings = 0,
            QualityRating = 10,
            RefreshmentRating = 10
        };
    }
}
