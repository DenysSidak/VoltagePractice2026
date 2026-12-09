using System;
using System.Collections.Generic;
using System.Text;

namespace VoltagePractice2026.Constants
{
    public static class DeviceNames
    {
        public const string Solar = "СЕС";
        public const string Solar2 = "СЕС 2";
        public const string Uze = "Узе";
        public const string Network = "Мережа";
        public const string Consumption = "Споживання";
        public const string Capacitor = "Конденсаторна установка";

        public static IReadOnlyList<string> All { get; } =
           Array.AsReadOnly(new string[]
           {
                Solar,
                Solar2,
                Uze,
                Network,
                Consumption,
                Capacitor
           });
    }
}
