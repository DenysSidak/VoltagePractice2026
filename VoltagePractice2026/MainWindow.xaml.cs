using System.Collections.Generic;
using System.Windows;
using VoltagePractice2026.Models;

namespace VoltagePractice2026
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void UpdateModbusData(
             Dictionary<string, Dictionary<string, float>> data)
        {
            Dispatcher.Invoke(() =>
            {
                if (data.TryGetValue("СЕС", out var solarParameters))
                {
                    SolarAnalyzer.DisplayState = ConvertToState(solarParameters);
                }
                

                if (data.TryGetValue("Узе", out var uzeParameters))
                {
                    UzeAnalyzer.DisplayState = ConvertToState(uzeParameters);
                }
                

                if (data.TryGetValue("СЕС 2", out var solar2Parameters))
                {
                    Solar2Analyzer.DisplayState = ConvertToState(solar2Parameters);
                }

                if (data.TryGetValue("Мережа", out var networkParameters))
                {
                    NetworkAnalyzer.DisplayState = ConvertToState(networkParameters);
                }

                if (data.TryGetValue("Споживання", out var consumptionParameters))
                {
                    ConsumptionAnalyzer.DisplayState = ConvertToState(consumptionParameters);
                }

                if (data.TryGetValue("Конденсаторна установка", out var capacitorParameters))
                {
                    CapacitorAnalyzer.DisplayState = ConvertToState(capacitorParameters);
                }
            });
        }

        // Перетворення словника у NetworkAnalizerState
        private static NetworkAnalizerState ConvertToState(Dictionary<string, float> parameters)
        {
            float Get(string key)
            {
                return parameters.TryGetValue(key, out float value) ? value : float.NaN;
            }

            return new NetworkAnalizerState
            {
                Current_A = Get("Current_A"),
                Current_B = Get("Current_B"),
                Current_C = Get("Current_C"),

                Voltage_A_B = Get("Voltage_A_B"),
                Voltage_B_C = Get("Voltage_B_C"),
                Voltage_C_A = Get("Voltage_C_A"),

                Voltage_A_N = Get("Voltage_A_N"),
                Voltage_B_N = Get("Voltage_B_N"),
                Voltage_C_N = Get("Voltage_C_N"),

                Active_Power_Total = Get("Active_Power_Total"),
                Reactive_Power_Total = Get("Reactive_Power_Total"),
                Apparent_Power_Total = Get("Apparent_Power_Total"),

                Power_Factor_Total = Get("Power_Factor_Total"),
                Frequency = Get("Frequency"),

                Active_Energy_Received_Out_OF_Load = Get("Active_Energy_Received_Out_OF_Load"),

                Active_Energy_Delivered_Into_Load = Get("Active_Energy_Delivered_Into_Load")
            };
        }
    }
}
