
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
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

    private readonly Dictionary<string, View> cards = new();

    private Dictionary<string, NetworkAnalyzerDto> states = new();

    private readonly NetworkAnalyzerDto emptyState = new();

    private string? selectedDevice;

    public MainPage()
    {
        InitializeComponent();

        InitializeDevices();
    }

    // Створення карток пристроїв
    private void InitializeDevices()
    {
        var template =
            (DataTemplate)Resources["DeviceCardTemplate"];

        foreach (var name in DeviceNames.All)
        {
            var card = (View)template.CreateContent();

            card.BindingContext =
                new KeyValuePair<string, NetworkAnalyzerDto>(
                    name, emptyState);

            var tap = new TapGestureRecognizer();

            tap.Tapped += (_, _) => ShowDetails(name);

            card.GestureRecognizers.Add(tap);

            cards.Add(name, card);

            DevicesList.Children.Add(card);
        }
    }

    // Запуск автоматичного оновлення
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

    // Зупинка автоматичного оновлення
    protected override void OnDisappearing()
    {
        var source = cancellation;

        cancellation = null;

        source?.Cancel();

        base.OnDisappearing();
    }

    // Цикл оновлення
    private async Task UpdateLoopAsync(
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await LoadDataAsync(cancellationToken);

            await Task.Delay(
                TimeSpan.FromSeconds(1),
                cancellationToken);
        }
    }

    // Отримання показників від API
    private async Task LoadDataAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await apiService
                .GetCurrentAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            UpdateDevices(data);

            StatusLabel.Text = "API доступний";
            StatusLabel.TextColor = Colors.LightGreen;

            LastUpdateLabel.Text =
                $"Останнє оновлення: {DateTime.Now:HH:mm:ss}";

            ErrorLabel.IsVisible = false;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            cancellationToken.ThrowIfCancellationRequested();

            apiService.ClearSession();

            cancellation?.Cancel();

            if (Window is not null)
            {
                Window.Page = new LoginPage();
            }
        }
        catch (Exception ex)
        {
            cancellationToken.ThrowIfCancellationRequested();

            StatusLabel.Text = "Немає з'єднання";
            StatusLabel.TextColor = Colors.Red;

            LastUpdateLabel.Text =
                "Очікування підключення...";

            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;

            UpdateDevices();
        }
    }

    // Отримання стану конкретного пристрою
    private NetworkAnalyzerDto GetState(string device)
    {
        return states.TryGetValue(device, out var state)
            ? state
            : emptyState;
    }

    // Оновлення наявних карток
    private void UpdateDevices(
        Dictionary<string, NetworkAnalyzerDto>? data = null)
    {
        states = data ?? new();

        foreach (var card in cards)
        {
            card.Value.BindingContext =
                new KeyValuePair<string, NetworkAnalyzerDto>(
                    card.Key,
                    GetState(card.Key));
        }

        // Оновлення відкритого пристрою
        if (selectedDevice != null)
        {
            DetailsCard.BindingContext =
                GetState(selectedDevice);
        }
    }

    // Відкриття детальних показників
    private async void ShowDetails(string device)
    {
        selectedDevice = device;

        DetailsTitle.Text = device;

        DetailsCard.BindingContext = GetState(device);

        DevicesScroll.IsVisible = false;

        MainActions.IsVisible = false;

        DetailsScroll.IsVisible = true;

        BackButton.IsVisible = true;

        await DetailsScroll.ScrollToAsync(0, 0, false);
    }

    // Повернення до списку
    private void ShowDevices()
    {
        selectedDevice = null;

        DetailsScroll.IsVisible = false;

        BackButton.IsVisible = false;

        DevicesScroll.IsVisible = true;

        MainActions.IsVisible = true;
    }

    private void BackButton_Clicked(
        object sender, EventArgs e)
    {
        ShowDevices();
    }

    // Системна кнопка Назад на Android
    protected override bool OnBackButtonPressed()
    {
        if (selectedDevice != null)
        {
            ShowDevices();

            return true;
        }

        return base.OnBackButtonPressed();
    }

    // Відкриття історії
    private async void HistoryButton_Clicked(
        object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new HistoryPage());
    }

    // Вихід з облікового запису
    private async void LogoutButton_Clicked(
        object sender, EventArgs e)
    {
        bool result = await DisplayAlertAsync(
            "Вихід",
            "Ви дійсно бажаєте вийти?",
            "Так",
            "Ні");

        if (!result)
            return;

        LogoutButton.IsEnabled = false;

        cancellation?.Cancel();

        bool revoked = await apiService.LogoutAsync();

        if (!revoked)
        {
            await DisplayAlertAsync(
                "З'єднання відсутнє",
                "Ви вийшли з облікового запису на телефоні, " +
                "але сервер не підтвердив видалення токена.",
                "OK");
        }

        if (Window is not null)
        {
            Window.Page = new LoginPage();
        }
    }
}
