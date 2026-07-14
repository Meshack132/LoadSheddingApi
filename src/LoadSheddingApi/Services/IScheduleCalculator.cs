using LoadSheddingApi.Models;

namespace LoadSheddingApi.Services;

/// <summary>
/// Computes outage windows for a group/stage/date combination.
///
/// This interface is the seam where a real data source would plug in —
/// e.g. an <c>EskomSePushScheduleCalculator</c> calling the EskomSePush API
/// instead of the synthetic algorithm in <see cref="DeterministicScheduleCalculator"/>.
/// Nothing else in the app would need to change.
/// </summary>
public interface IScheduleCalculator
{
    DaySchedule GetSchedule(int groupNumber, int stage, DateOnly date);
    CurrentStatus GetCurrentStatus(int groupNumber, int stage, DateTime nowLocal);
}
