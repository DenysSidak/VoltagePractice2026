namespace VoltagePractice2026.Models;

public enum HistoryPeriod
{
    Hour,
    Day
}

public class AggregatedHistoryRow : HistoryRow
{
    public NetworkAnalyzerDto Minimum { get; set; } = new();

    public NetworkAnalyzerDto Maximum { get; set; } = new();
}