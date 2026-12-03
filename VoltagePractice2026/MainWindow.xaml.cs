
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

            var testData = new Dictionary<string, Dictionary<string, float>>
            {
                ["СЕС"] = new Dictionary<string, float>
                {
                    ["Current_A"] = 12.5f,
                    ["Current_B"] = 13.2f,
                    ["Current_C"] = 11.8f,

                    ["Voltage_A_B"] = 400.5f,
                    ["Voltage_B_C"] = 399.8f,
                    ["Voltage_C_A"] = 401.2f,

                    ["Voltage_A_N"] = 230.5f,
                    ["Voltage_B_N"] = 229.8f,
                    ["Voltage_C_N"] = 231.2f,

                    ["Active_Power_Total"] = 8.4f,
                    ["Reactive_Power_Total"] = 2.1f,
                    ["Apparent_Power_Total"] = 8.7f,

                    ["Power_Factor_Total"] = 0.96f,
                    ["Frequency"] = 50.0f,

                    ["Active_Energy_Received_Out_OF_Load"] = 1250.5f,
                    ["Active_Energy_Delivered_Into_Load"] = 980.2f
                }
            };

            UpdateModbusData(testData);
        }

        private void UpdateModbusData(
            Dictionary<string, Dictionary<string, float>> data)
        {
            Dispatcher.Invoke(() =>
            {
                if (data.TryGetValue("СЕС", out var parameters))
                {
                    SolarAnalyzer.DisplayState =
                        ConvertToState(parameters);
                }
                else
                {
                    SolarAnalyzer.DisplayState = null;
                }
            });
        }

        // Перетворення словника у NetworkAnalizerState
        private static NetworkAnalizerState ConvertToState(
            Dictionary<string, float> parameters)
        {
            float Get(string key)
            {
                return parameters.TryGetValue(key, out float value)
                    ? value
                    : float.NaN;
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

                Active_Energy_Received_Out_OF_Load =
                    Get("Active_Energy_Received_Out_OF_Load"),

                Active_Energy_Delivered_Into_Load =
                    Get("Active_Energy_Delivered_Into_Load")
            };
        }
    }
}
