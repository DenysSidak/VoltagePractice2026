using System.Data;
using System.Text;
using VoltagePractice2026.Constants;
using VoltagePractice2026.Mobile.Services;

namespace VoltagePractice2026.Mobile;

public partial class MainPage : ContentPage
{
    private readonly ApiService apiService = new();

    public MainPage()
    {
        InitializeComponent();
    }

    private async void LoadButton_Clicked(
        object sender, EventArgs e)
    {
        LoadButton.IsEnabled = false;
        StatusLabel.Text = "Підключення...";
        StatusLabel.TextColor = Colors.Orange;

        try
        {
            var states = await apiService.GetCurrentAsync();

            StatusLabel.Text = "API доступний";
            StatusLabel.TextColor = Colors.LightGreen;

            var text = new StringBuilder();

            foreach (var device in DeviceNames.All)
            {
                if (!states.TryGetValue(device, out var state))
                    continue;

                text.AppendLine(device);
                text.AppendLine("--------------------");

                text.AppendLine(
                    $"Струм A: {FormatValue(state.Current_A)} А");

                text.AppendLine(
                    $"Струм B: {FormatValue(state.Current_B)} А");

                text.AppendLine(
                    $"Струм C: {FormatValue(state.Current_C)} А");

                text.AppendLine(
                    $"Напруга: {FormatValue(state.Voltage_A_N)} В");

                text.AppendLine(
                    $"Частота: {FormatValue(state.Frequency)} Гц");

                text.AppendLine();
            }

            DataLabel.Text = text.Length > 0
                ? text.ToString()
                : "Дані відсутні";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = "Помилка підключення";
            StatusLabel.TextColor = Colors.Red;

            DataLabel.Text = ex.Message;
        }
        finally
        {
            LoadButton.IsEnabled = true;
        }
    }

    private static string FormatValue(double? value)
    {
        return value?.ToString("F2") ?? "—";
    }
}
