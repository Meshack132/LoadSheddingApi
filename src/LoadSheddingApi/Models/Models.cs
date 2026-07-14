namespace LoadSheddingApi.Models;

/// <summary>A 2-hour outage slot within a day. Eskom's real schedule uses 12 such slots/day.</summary>
public record ScheduleSlot(TimeOnly Start, TimeOnly End);

/// <summary>A suburb/area grouping. Eskom assigns every address to one of several numbered groups.</summary>
public record LoadSheddingArea(int GroupNumber, string Name, string Municipality);

/// <summary>The computed outage windows for one area on one day, at a given stage.</summary>
public record DaySchedule(
    DateOnly Date,
    int GroupNumber,
    int Stage,
    IReadOnlyList<ScheduleSlot> OutageSlots
);

/// <summary>Answer to "is my area currently in an outage?"</summary>
public record CurrentStatus(
    int GroupNumber,
    int Stage,
    bool IsCurrentlyOff,
    ScheduleSlot? CurrentOrNextSlot,
    string Message
);
