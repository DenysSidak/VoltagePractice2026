using Google.Android.Material.LoadingIndicator;
using System;
using System.Linq;
using System.Threading.Tasks;
using VoltagePractice2026.Constants;
using VoltagePractice2026.Mobile.Services;
using System.Collections.Generic;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Mobile;

public partial class HistoryPage : ContentPage
{
    private readonly ApiService apiService = new();

    public HistoryPage()
    {
        InitializeComponent();

        HistoryDatePicker.Date = DateTime.Today;

        HistoryDatePicker.MaximumDate = DateTime.Today;

        DevicePicker.ItemsSource = new[] { "Усі пристрої" }
            .Concat(DeviceNames.All)
            .ToList();

        DevicePicker.SelectedIndex = 0;
    }

    private async void RefreshButton_Clicked(
        object sender, EventArgs e)
    {
        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        RefreshButton.IsEnabled = false;

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        StatusLabel.Text = "Завантаження історії...";
        StatusLabel.TextColor = Colors.Orange;

        HistoryView.ItemsSource = null;

        try
        {
            DateTime? selectedDate = HistoryDatePicker.Date;

            if (selectedDate == null)
            {
                StatusLabel.Text = "Виберіть дату";
                return;
            }

            string? device = DevicePicker.SelectedIndex <= 0
                ? null
                : DevicePicker.SelectedItem as string;

            var history = await apiService.GetHistoryAsync(
                selectedDate.Value, device);

            HistoryView.ItemsSource = history;

            if (history.Count == 0)
            {
                StatusLabel.Text = "Записи відсутні";
                StatusLabel.TextColor = Colors.Orange;
            }
            else
            {
                StatusLabel.Text =
                    $"Знайдено записів: {history.Count}";

                StatusLabel.TextColor = Colors.LightGreen;
            }
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Помилка: {ex.Message}";
            StatusLabel.TextColor = Colors.Red;
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;

            RefreshButton.IsEnabled = true;
        }
    }

    private async void BackButton_Clicked(
        object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private async void GraphButton_Clicked(
    object sender, EventArgs e)
    {
        if (HistoryView.ItemsSource is not IEnumerable<HistoryRow> rows || !rows.Any())
        {
            StatusLabel.Text = "Спочатку завантажте історію";
            StatusLabel.TextColor = Colors.Orange;

            return;
        }

        await Navigation.PushModalAsync( new GraphPage(rows));
    }
}
