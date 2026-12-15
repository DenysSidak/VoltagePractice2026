using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VoltagePractice2026.Constants;
using VoltagePractice2026.Models;
using VoltagePractice2026.Mobile.Services;

namespace VoltagePractice2026.Mobile;

public partial class MainPage : ContentPage
{
    private readonly ApiService apiService = new();

    private CancellationTokenSource? cancellation;

    public MainPage()
    {
        InitializeComponent();

        UpdateDevices();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (cancellation != null)
            return;

        var source = new CancellationTokenSource();
        cancellation = source;

        try
        {
            await UpdateLoopAsync(source.Token);
        }
        catch (OperationCanceledException)
            when (source.IsCancellationRequested)
        {
        }
        finally
        {
            if (cancellation == source)
                cancellation = null;

            source.Dispose();
        }
    }

    protected override void OnDisappearing()
    {
        var source = cancellation;
        cancellation = null;

        source?.Cancel();

        base.OnDisappearing();
    }

    private async Task UpdateLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await LoadDataAsync(cancellationToken);

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        try
        {
            var states = await apiService.GetCurrentAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            UpdateDevices(states);

            StatusLabel.Text = "API доступний";
            StatusLabel.TextColor = Colors.LightGreen;

            LastUpdateLabel.Text = $"Останнє оновлення: {DateTime.Now:HH:mm:ss}";

            ErrorLabel.IsVisible = false;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            cancellationToken.ThrowIfCancellationRequested();

            StatusLabel.Text = "Немає з'єднання";
            StatusLabel.TextColor = Colors.Red;

            LastUpdateLabel.Text = "Очікування підключення...";

            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;

            UpdateDevices();
        }
    }

    private void UpdateDevices(Dictionary<string, NetworkAnalyzerDto>? states = null)
    {
        DevicesView.ItemsSource = DeviceNames.All
            .Select(device =>
                new KeyValuePair<string, NetworkAnalyzerDto>(
                    device,
                    states != null &&
                    states.TryGetValue(device, out var state)
                        ? state
                        : new NetworkAnalyzerDto()))
            .ToList();
    }

    private async void HistoryButton_Clicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new HistoryPage());
    }
}
