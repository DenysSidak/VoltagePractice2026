using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using VoltagePractice2026.Modbus;

namespace VoltagePractice2026
{
    public partial class MainWindow : Window
    {
        private readonly ModbusPollingService pollingService = new();
        private readonly CancellationTokenSource cancellation = new();
        private readonly DispatcherTimer uiTimer = new();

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

            await pollingService.StartAsync(
                App.PlcIp,
                502,
                1,
                TimeSpan.FromSeconds(1),
                cancellation.Token);
        }

        private void UpdateControls(object? sender, EventArgs e)
        {
            var states = pollingService.CurrentStates;

            if (states.TryGetValue("СЕС", out var solarState))
                SolarAnalyzer.DisplayState = solarState;

            if (states.TryGetValue("СЕС 2", out var solar2State))
                Solar2Analyzer.DisplayState = solar2State;

            if (states.TryGetValue("Узе", out var uzeState))
                UzeAnalyzer.DisplayState = uzeState;

            if (states.TryGetValue("Мережа", out var networkState))
                NetworkAnalyzer.DisplayState = networkState;

            if (states.TryGetValue("Споживання", out var consumptionState))
                ConsumptionAnalyzer.DisplayState = consumptionState;

            if (states.TryGetValue("Конденсаторна установка", out var capacitorState))
                CapacitorAnalyzer.DisplayState = capacitorState;
        }

        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            uiTimer.Stop();
            cancellation.Cancel();
        }

        private void HistoryButton_Click(object sender, RoutedEventArgs e)
        {
            HistoryWindow historyWindow = new();

            historyWindow.Owner = this;

            historyWindow.Show();
        }
    }
}
