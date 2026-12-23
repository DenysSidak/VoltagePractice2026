using System;

namespace VoltagePractice2026.Models
{
    public class Measurement
    {
        public long Id { get; set; }

        public string DeviceName { get; set; } = "";

        public string ParameterName { get; set; } = "";

        public double Value { get; set; }

        public DateTime RecordedAt { get; set; }
    }

    public class MeasurementAggregate
    {
        public string DeviceName { get; set; } = "";

        public string ParameterName { get; set; } = "";

        public string PeriodType { get; set; } = "";

        public DateTime PeriodStart { get; set; }

        public double Value { get; set; }

        public double MinValue { get; set; }

        public double MaxValue { get; set; }
    }
}