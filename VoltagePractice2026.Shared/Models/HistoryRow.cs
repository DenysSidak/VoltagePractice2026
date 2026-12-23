using System;

namespace VoltagePractice2026.Models
{
    public class HistoryRow : NetworkAnalyzerDto
    {
        public DateTime RecordedAt { get; set; }

        public DateTime LocalTime => RecordedAt.ToLocalTime();

        public string DeviceName { get; set; } = "";
    }
}