using System.Windows.Controls;
using System.Collections.Generic;
using System.Windows.Controls;

namespace VoltagePractice2026.UserControls
{
public partial class NetworkAnalyzerControl : UserControl
{
        public NetworkAnalyzerControl()
        {
            InitializeComponent();
        }
        public void UpdateData(string nodeName, Dictionary<string, float> parameters)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke (() => UpdateData(nodeName, parameters));
                return;
            }

            NodeTitle.Text = nodeName;

            PowerText.Text = $"{GetValue(parameters, "Active_Power_Total"):F2}";

            CurrentAText.Text = $"A: {GetValue(parameters, "Current_A"):F2}";

            CurrentBText.Text = $"B: {GetValue(parameters, "Current_B"):F2}";

            CurrentCText.Text = $"C: {GetValue(parameters, "Current_C"):F2}";

            VoltageAText.Text = $"A-N: {GetValue(parameters, "Voltage_A_N"):F2}";

            VoltageBText.Text = $"B-N: {GetValue(parameters, "Voltage_B_N"):F2}";

            VoltageCText.Text = $"C-N: {GetValue(parameters, "Voltage_C_N"):F2}";

            VoltageABText.Text = $"A-B: {GetValue(parameters, "Voltage_A_B"):F2}";

            VoltageBCText.Text = $"B-C: {GetValue(parameters, "Voltage_B_C"):F2}";

            VoltageCAText.Text = $"C-A: {GetValue(parameters, "Voltage_C_A"):F2}";

            ReactivePowerText.Text = $"Реактивна: {GetValue(parameters, "Reactive_Power_Total"):F2}";

            ApparentPowerText.Text = $"Повна: {GetValue(parameters, "Apparent_Power_Total"):F2}";

            PowerFactorText.Text = $"Коефіцієнт: {GetValue(parameters, "Power_Factor_Total"):F2}";

            FrequencyText.Text = $"{GetValue(parameters, "Frequency"):F2}";

            EnergyReceivedText.Text = $"Отримана: {GetValue(parameters, "Active_Energy_Received_Out_OF_Load"):F2}";

            EnergyDeliveredText.Text = $"Віддана: {GetValue(parameters, "Active_Energy_Delivered_Into_Load"):F2}";
        }

        private float GetValue(
            Dictionary<string, float> parameters,
            string key)
        {
            if (parameters.TryGetValue(key, out float value))
            {
                return value;
            }

            return float.NaN;
        }
    }
}