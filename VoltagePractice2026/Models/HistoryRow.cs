using System;

namespace VoltagePractice2026.Models
{
    public class HistoryRow
    {
        public DateTime RecordedAt { get; set; }

        public DateTime LocalTime => RecordedAt.ToLocalTime();

        public string DeviceName { get; set; } = "";

        public double? Current_A { get; set; }
        public double? Current_B { get; set; }
        public double? Current_C { get; set; }

        public double? Voltage_A_B { get; set; }
        public double? Voltage_B_C { get; set; }
        public double? Voltage_C_A { get; set; }

        public double? Voltage_A_N { get; set; }
        public double? Voltage_B_N { get; set; }
        public double? Voltage_C_N { get; set; }

        public double? Active_Power_Total { get; set; }
        public double? Reactive_Power_Total { get; set; }
        public double? Apparent_Power_Total { get; set; }

        public double? Power_Factor_Total { get; set; }
        public double? Frequency { get; set; }

        public double? Active_Energy_Received_Out_OF_Load { get; set; }
        public double? Active_Energy_Delivered_Into_Load { get; set; }
    }
}
