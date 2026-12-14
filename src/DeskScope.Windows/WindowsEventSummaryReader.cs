using System.Diagnostics.Eventing.Reader;

namespace DeskScope.Windows;

public sealed record WindowsEventSummary(
    DateTimeOffset? TimeCreated,
    string LogName,
    string ProviderName,
    int EventId,
    string Level);

public sealed record WindowsEventSummaryResult(
    IReadOnlyList<WindowsEventSummary> Events,
    IReadOnlyList<string> UnavailableLogs);

/// <summary>
/// Reads a small, recent, metadata-only view of Windows warning and error events.
/// Event messages and payloads are deliberately never accessed.
/// </summary>
public static class WindowsEventSummaryReader
{
    private static readonly string[] LogNames = ["System", "Application"];

    public static WindowsEventSummaryResult ReadRecent(int maxPerLog = 10)
    {
        maxPerLog = Math.Clamp(maxPerLog, 1, 25);
        var events = new List<WindowsEventSummary>();
        var unavailableLogs = new List<string>();

        foreach (var logName in LogNames)
        {
            try
            {
                var query = new EventLogQuery(
                    logName,
                    PathType.LogName,
                    "*[System[(Level=1 or Level=2 or Level=3)]]")
                {
                    ReverseDirection = true
                };

                using var reader = new EventLogReader(query);
                for (var index = 0; index < maxPerLog; index++)
                {
                    using var record = reader.ReadEvent();
                    if (record is null)
                    {
                        break;
                    }

                    var level = record.Level switch
                    {
                        1 => "Critical",
                        2 => "Error",
                        3 => "Warning",
                        _ => "Other"
                    };

                    DateTimeOffset? createdAt = record.TimeCreated is DateTime time
                        ? new DateTimeOffset(time.ToUniversalTime())
                        : null;

                    events.Add(new WindowsEventSummary(
                        createdAt,
                        record.LogName ?? logName,
                        string.IsNullOrWhiteSpace(record.ProviderName) ? "Unknown provider" : record.ProviderName,
                        record.Id,
                        level));
                }
            }
            catch (EventLogException)
            {
                unavailableLogs.Add(logName);
            }
            catch (UnauthorizedAccessException)
            {
                unavailableLogs.Add(logName);
            }
            catch (InvalidOperationException)
            {
                unavailableLogs.Add(logName);
            }
        }

        return new WindowsEventSummaryResult(
            events.OrderByDescending(item => item.TimeCreated).ToArray(),
            unavailableLogs);
    }
}
