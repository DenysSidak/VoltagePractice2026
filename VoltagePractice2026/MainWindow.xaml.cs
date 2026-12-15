using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using VoltagePractice2026.Modbus;
using System.Threading.Tasks;
using VoltagePractice2026.Telegram;
using VoltagePractice2026.Models;
using System.Collections.Generic;
using System.Linq;
using VoltagePractice2026.Constants;
using System.Diagnostics;
using VoltagePractice2026.Database;

using VoltagePractice2026.Api;

namespace VoltagePractice2026
{
    public partial class MainWindow : Window
    {
        private readonly ModbusPollingService pollingService = new();
        private readonly CancellationTokenSource cancellation = new();
        private readonly DispatcherTimer uiTimer = new();
        private readonly VoltageApiService apiService = new();
        private TelegramBotService? telegramBot;
        private List<HistoryRow> graphHistory = new();

        public MainWindow()
        {
            InitializeComponent();

            uiTimer.Interval = TimeSpan.FromSeconds(1);
            uiTimer.Tick += UpdateControls;
            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            uiTimer.Start();

            StartTelegramBot();

            _ = SaveMinutesAsync(cancellation.Token);

            // Запуск Web API
            try
            {
                await apiService.StartAsync(
                    pollingService,
                    cancellation.Token);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка запуску API: " + ex.Message);
            }

            // Запуск Modbus-сервісу
            await Task.WhenAll(
                pollingService.StartAsync(
                    "127.0.0.1",
                    502,
                    1,
                    TimeSpan.FromSeconds(1),
                    cancellation.Token),

                pollingService.StartCounterTestAsync(
                    "192.168.1.101",
                    502,
                    1,
                    TimeSpan.FromSeconds(1),
                    cancellation.Token)
            );
        }

        private void UpdateControls(object? sender, EventArgs e)
        {
            var states = pollingService.CurrentStates;

            if (states.TryGetValue(DeviceNames.Solar, out var solarState))
                SolarAnalyzer.DisplayState = solarState;

            if (states.TryGetValue(DeviceNames.Solar2, out var solar2State))
                Solar2Analyzer.DisplayState = solar2State;

            if (states.TryGetValue(DeviceNames.Uze, out var uzeState))
                UzeAnalyzer.DisplayState = uzeState;

            if (states.TryGetValue(DeviceNames.Network, out var networkState))
                NetworkAnalyzer.DisplayState = networkState;

            if (states.TryGetValue(DeviceNames.Consumption, out var consumptionState))
                ConsumptionAnalyzer.DisplayState = consumptionState;

            if (states.TryGetValue(DeviceNames.Capacitor, out var capacitorState))
                CapacitorAnalyzer.DisplayState = capacitorState;
        }

        private async void MainWindow_Closed(object? sender, EventArgs e)
        {
            uiTimer.Stop();

            cancellation.Cancel();

            try
            {
                await apiService.StopAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        private void HistoryButton_Click(object sender, RoutedEventArgs e)
        {
            HistoryWindow historyWindow = new();

            historyWindow.Owner = this;

            historyWindow.Show();
        }

        public void SetGraphHistory(IEnumerable<HistoryRow> history)
        {
            graphHistory = history.ToList();
        }

        private void StartTelegramBot()
        {
            // Отримання токена
            string? token = Environment.GetEnvironmentVariable("VOLTAGE_BOT_TOKEN", EnvironmentVariableTarget.User);

            if (string.IsNullOrWhiteSpace(token))
            {
                MessageBox.Show("Не знайдено токен Telegram-бота");
                return;
            }

            telegramBot = new TelegramBotService(token, deviceName => Dispatcher.InvokeAsync(() => GetDeviceData(deviceName)).Task, cancellation.Token);

            telegramBot.Start();
        }

        private string GetDeviceData(string deviceName)
        {
            // Отримуємо стан вибраного блоку
            NetworkAnalizerState? state = deviceName switch
            {
                DeviceNames.Solar => SolarAnalyzer.DisplayState,

                DeviceNames.Solar2 => Solar2Analyzer.DisplayState,

                DeviceNames.Uze => UzeAnalyzer.DisplayState,

                DeviceNames.Network => NetworkAnalyzer.DisplayState,

                DeviceNames.Consumption => ConsumptionAnalyzer.DisplayState,

                DeviceNames.Capacitor => CapacitorAnalyzer.DisplayState, _ => null
            };

            // Перевіряємо наявність даних
            if (state == null)
            {
                return $"{deviceName}: дані відсутні";
            }

            // Формуємо текст повідомлення
            return
                $"📊 {deviceName}\n\n" +

                $"🔌 Струм:\n" +
                $"A: {state.Current_A:F2} А\n" +
                $"B: {state.Current_B:F2} А\n" +
                $"C: {state.Current_C:F2} А\n\n" +

                $"⚡ Лінійна напруга:\n" +
                $"A-B: {state.Voltage_A_B:F2} В\n" +
                $"B-C: {state.Voltage_B_C:F2} В\n" +
                $"C-A: {state.Voltage_C_A:F2} В\n\n" +

                $"⚡ Фазна напруга:\n" +
                $"A-N: {state.Voltage_A_N:F2} В\n" +
                $"B-N: {state.Voltage_B_N:F2} В\n" +
                $"C-N: {state.Voltage_C_N:F2} В\n\n" +

                $"📈 Потужність:\n" +
                $"Активна: {state.Active_Power_Total:F2} Вт\n" +
                $"Реактивна: {state.Reactive_Power_Total:F2} вар\n" +
                $"Повна: {state.Apparent_Power_Total:F2} ВА\n" +
                $"Коефіцієнт: {state.Power_Factor_Total:F2}\n\n" +

                $"Частота: {state.Frequency:F2} Гц\n\n" +

                $"🔋 Енергія:\n" +
                $"Отримана: {state.Active_Energy_Received_Out_OF_Load:F2}\n" +
                $"Віддана: {state.Active_Energy_Delivered_Into_Load:F2}\n\n" +

                $"Час запиту: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
        }

        private void GraphButton_Click(object sender, RoutedEventArgs e)
        {
            if (graphHistory.Count == 0)
            {
                MessageBox.Show("Спочатку завантажте записи у вікні історії");

                return;
            }

            GraphWindow graphWindow = new GraphWindow(graphHistory);

            graphWindow.Owner = this;

            graphWindow.Show();
        }

        private void TelegramSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            TelegramSettingsWindow settingsWindow = new();

            settingsWindow.Owner = this;

            settingsWindow.ShowDialog();
        }

        private void UsersButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new UsersWindow
            {
                Owner = this
            };

            window.ShowDialog();
        }

        private async Task SaveMinutesAsync(CancellationToken cancellationToken)
        {
            var databaseService = new DatabaseService();

            // Вимірювання, які очікують запису
            var pending = new List<Measurement>();

            // Таймер на одну хвилину
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

            try
            {
                while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
                {
                    // Отримання середніх показників
                    var measurements = pollingService.Aggregator.DrainAverages();

                    pending.AddRange(measurements);

                    if (pending.Count == 0)
                        continue;

                    try
                    {
                        // Запис у PostgreSQL
                        await databaseService.WriteAsync(pending,cancellationToken);

                        Debug.WriteLine($"Записано в БД: {pending.Count}");

                        // Очищення після успішного запису
                        pending.Clear();
                    }
                    catch (OperationCanceledException)
                        when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Помилка запису в БД: {ex.Message}");
                    }
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Завершення роботи при закритті програми
            }
        }

    }
}
