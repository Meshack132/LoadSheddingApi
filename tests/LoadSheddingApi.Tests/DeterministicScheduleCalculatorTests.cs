using LoadSheddingApi.Services;
using Xunit;

namespace LoadSheddingApi.Tests;

public class DeterministicScheduleCalculatorTests
{
    private readonly DeterministicScheduleCalculator _calculator = new();

    [Fact]
    public void GetSchedule_Stage0_ReturnsNoOutageSlots()
    {
        var schedule = _calculator.GetSchedule(1, stage: 0, new DateOnly(2026, 7, 14));

        Assert.Empty(schedule.OutageSlots);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(8)]
    public void GetSchedule_StageN_ReturnsExactlyNSlots(int stage)
    {
        var schedule = _calculator.GetSchedule(5, stage, new DateOnly(2026, 7, 14));

        Assert.Equal(stage, schedule.OutageSlots.Count);
    }

    [Fact]
    public void GetSchedule_SameInputs_AlwaysProducesSameOutput()
    {
        // Determinism is the entire point of this algorithm — no randomness, no external state.
        var date = new DateOnly(2026, 7, 14);

        var first = _calculator.GetSchedule(3, 4, date);
        var second = _calculator.GetSchedule(3, 4, date);

        Assert.Equal(first.OutageSlots, second.OutageSlots);
    }

    [Fact]
    public void GetSchedule_DifferentGroups_ProduceDifferentSchedules()
    {
        // Not a hard guarantee for every possible pair, but true for these specific
        // well-known inputs — demonstrates the hash actually varies by group.
        var date = new DateOnly(2026, 7, 14);

        var group1 = _calculator.GetSchedule(1, 4, date);
        var group2 = _calculator.GetSchedule(2, 4, date);

        Assert.NotEqual(group1.OutageSlots, group2.OutageSlots);
    }

    [Fact]
    public void GetSchedule_DifferentDays_ProduceDifferentSchedulesWithinCycle()
    {
        var group = 7;
        var stage = 4;

        var day1 = _calculator.GetSchedule(group, stage, new DateOnly(2026, 7, 14));
        var day2 = _calculator.GetSchedule(group, stage, new DateOnly(2026, 7, 15));

        // Not guaranteed mathematically for all inputs, but with 12 slots choose 4,
        // consecutive days differing is the overwhelmingly likely (and desired) case.
        Assert.NotEqual(day1.OutageSlots, day2.OutageSlots);
    }

    [Fact]
    public void GetSchedule_Cycles_RepeatEvery16Days()
    {
        var group = 9;
        var stage = 3;
        var date = new DateOnly(2026, 7, 14);

        var original = _calculator.GetSchedule(group, stage, date);
        var sixteenDaysLater = _calculator.GetSchedule(group, stage, date.AddDays(16));

        Assert.Equal(original.OutageSlots, sixteenDaysLater.OutageSlots);
    }

    [Fact]
    public void GetSchedule_SlotsAreSortedChronologically()
    {
        var schedule = _calculator.GetSchedule(6, 6, new DateOnly(2026, 7, 14));

        var starts = schedule.OutageSlots.Select(s => s.Start).ToList();
        var sorted = starts.OrderBy(t => t).ToList();

        Assert.Equal(sorted, starts);
    }

    [Fact]
    public void GetSchedule_SlotsAreExactlyTwoHoursApart()
    {
        var schedule = _calculator.GetSchedule(2, 8, new DateOnly(2026, 7, 14));

        foreach (var slot in schedule.OutageSlots.Where(s => s.Start.Hour != 22))
        {
            var expectedEnd = slot.Start.AddHours(2);
            Assert.Equal(expectedEnd, slot.End);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(17)]
    [InlineData(-1)]
    public void GetSchedule_InvalidGroup_ThrowsArgumentOutOfRange(int invalidGroup)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.GetSchedule(invalidGroup, 4, new DateOnly(2026, 7, 14)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(9)]
    public void GetSchedule_InvalidStage_ThrowsArgumentOutOfRange(int invalidStage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.GetSchedule(1, invalidStage, new DateOnly(2026, 7, 14)));
    }

    [Fact]
    public void GetCurrentStatus_DuringOutageSlot_ReportsCurrentlyOff()
    {
        // Find a date/group/stage where we know a specific slot is active, then
        // set "now" to fall inside it.
        var date = new DateOnly(2026, 7, 14);
        var schedule = _calculator.GetSchedule(4, 8, date); // stage 8 = max slots, easy to find one
        Assert.NotEmpty(schedule.OutageSlots);

        var slot = schedule.OutageSlots[0];
        var nowInsideSlot = date.ToDateTime(slot.Start).AddMinutes(30);

        var status = _calculator.GetCurrentStatus(4, 8, nowInsideSlot);

        Assert.True(status.IsCurrentlyOff);
        Assert.NotNull(status.CurrentOrNextSlot);
    }

    [Fact]
    public void GetCurrentStatus_Stage0_NeverReportsOff()
    {
        var now = new DateTime(2026, 7, 14, 13, 0, 0);

        var status = _calculator.GetCurrentStatus(1, 0, now);

        Assert.False(status.IsCurrentlyOff);
    }
}
