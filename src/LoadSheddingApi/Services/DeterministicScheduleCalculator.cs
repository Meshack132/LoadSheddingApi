using LoadSheddingApi.Models;

namespace LoadSheddingApi.Services;

/// <summary>
/// Generates a deterministic, structurally realistic load shedding schedule.
///
/// IMPORTANT: This is a synthetic model, not real Eskom data. Eskom's actual
/// schedule tables are published per-municipality and aren't reproducible from
/// a simple formula — they're proprietary lookup tables. What this class DOES
/// faithfully mirror is the real *structure* of load shedding:
///   - 12 two-hour slots per day (00:00–02:00, 02:00–04:00, ... 22:00–24:00)
///   - A 16-day rotating cycle across 16 groups, so no group gets the same
///     slots every day
///   - Higher stages mean more slots per day per group (stage N ≈ N outage
///     slots out of 12, roughly N×2 hours/day)
///
/// The selection of *which* slots a group gets on a given cycle day is
/// deterministic (same inputs always produce the same output) via a stable
/// hash — not random, and not read from any external table. This makes the
/// algorithm fully unit-testable without a database or external API.
/// </summary>
public class DeterministicScheduleCalculator : IScheduleCalculator
{
    private const int SlotsPerDay = 12;
    private const int CycleLengthDays = 16;
    private static readonly DateOnly CycleEpoch = new(2024, 1, 1);

    public DaySchedule GetSchedule(int groupNumber, int stage, DateOnly date)
    {
        ValidateInputs(groupNumber, stage);

        var cycleDay = ComputeCycleDay(date);
        var slotIndices = SelectOutageSlotIndices(groupNumber, cycleDay, stage);

        var slots = slotIndices
            .OrderBy(i => i)
            .Select(ToScheduleSlot)
            .ToList();

        return new DaySchedule(date, groupNumber, stage, slots);
    }

    public CurrentStatus GetCurrentStatus(int groupNumber, int stage, DateTime nowLocal)
    {
        ValidateInputs(groupNumber, stage);

        var today = DateOnly.FromDateTime(nowLocal);
        var nowTime = TimeOnly.FromDateTime(nowLocal);
        var todaySchedule = GetSchedule(groupNumber, stage, today);

        var currentSlot = todaySchedule.OutageSlots
            .FirstOrDefault(s => nowTime >= s.Start && nowTime < s.End);

        if (currentSlot is not null)
        {
            return new CurrentStatus(
                groupNumber, stage, IsCurrentlyOff: true, currentSlot,
                $"Power is currently out. Expected back around {currentSlot.End:HH:mm}."
            );
        }

        // Not currently off — find the next slot today, or the first slot tomorrow.
        var nextToday = todaySchedule.OutageSlots.FirstOrDefault(s => s.Start > nowTime);
        if (nextToday is not null)
        {
            return new CurrentStatus(
                groupNumber, stage, IsCurrentlyOff: false, nextToday,
                $"Power is on. Next outage today from {nextToday.Start:HH:mm} to {nextToday.End:HH:mm}."
            );
        }

        var tomorrow = GetSchedule(groupNumber, stage, today.AddDays(1));
        var nextSlot = tomorrow.OutageSlots.FirstOrDefault();
        var message = nextSlot is not null
            ? $"Power is on. No more outages today. Next outage tomorrow from {nextSlot.Start:HH:mm} to {nextSlot.End:HH:mm}."
            : "Power is on. No outages scheduled for today or tomorrow at this stage.";

        return new CurrentStatus(groupNumber, stage, IsCurrentlyOff: false, nextSlot, message);
    }

    // ─── Core algorithm ─────────────────────────────────────────────

    private static int ComputeCycleDay(DateOnly date)
    {
        var daysSinceEpoch = date.DayNumber - CycleEpoch.DayNumber;
        var mod = daysSinceEpoch % CycleLengthDays;
        return mod < 0 ? mod + CycleLengthDays : mod; // handle dates before the epoch
    }

    /// <summary>
    /// Picks `stage` distinct slot indices (0–11) for this group on this cycle day.
    /// Deterministic: ranks all 12 slots by a stable hash of (group, cycleDay, slot),
    /// then takes the top `stage` ranked slots.
    /// </summary>
    private static IReadOnlyList<int> SelectOutageSlotIndices(int groupNumber, int cycleDay, int stage)
    {
        return Enumerable.Range(0, SlotsPerDay)
            .Select(slot => (slot, score: StableHash(groupNumber, cycleDay, slot)))
            .OrderBy(x => x.score)
            .Take(stage)
            .Select(x => x.slot)
            .ToList();
    }

    /// <summary>Simple, stable, non-cryptographic hash combining three integers.</summary>
    private static long StableHash(int a, int b, int c)
    {
        unchecked
        {
            long h = 17;
            h = h * 31 + a;
            h = h * 31 + b;
            h = h * 31 + c;
            // Mix bits so nearby inputs don't produce nearby outputs.
            h ^= h >> 15;
            h *= 0x2545F4914F6CDD1DL;
            h ^= h >> 13;
            return h;
        }
    }

    private static ScheduleSlot ToScheduleSlot(int slotIndex)
    {
        var startHour = slotIndex * 2;
        var start = new TimeOnly(startHour, 0);
        var end = startHour == 22 ? new TimeOnly(23, 59, 59) : new TimeOnly(startHour + 2, 0);
        return new ScheduleSlot(start, end);
    }

    private static void ValidateInputs(int groupNumber, int stage)
    {
        if (groupNumber is < 1 or > 16)
            throw new ArgumentOutOfRangeException(nameof(groupNumber), "Group must be between 1 and 16.");
        if (stage is < 0 or > 8)
            throw new ArgumentOutOfRangeException(nameof(stage), "Stage must be between 0 and 8.");
    }
}
