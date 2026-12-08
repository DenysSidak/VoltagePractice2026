using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using VoltagePractice2026.Database;
using VoltagePractice2026.Models;

namespace VoltagePractice2026
{
    public partial class HistoryWindow : Window
    {
        private readonly DatabaseService databaseService = new();

        public HistoryWindow()
        {
            InitializeComponent();

            HistoryDate.SelectedDate = DateTime.Today;

            UpdateDeviceCount();
        }

        private async void HistoryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        private void SelectAllDevices_Click(object sender, RoutedEventArgs e)
        {
            foreach (var checkBox in DeviceFilterPanel.Children.OfType<CheckBox>())
            {
                checkBox.IsChecked = SelectAllDevices.IsChecked;
            }

            UpdateDeviceCount();
        }

        private void DeviceCheckBox_Click(object sender, RoutedEventArgs e)
        {
            SelectAllDevices.IsChecked = DeviceFilterPanel.Children.OfType<CheckBox>().All(c => c.IsChecked == true);

            UpdateDeviceCount();
        }

        private void UpdateDeviceCount()
        {
            int count = DeviceFilterPanel.Children.OfType<CheckBox>().Count(c => c.IsChecked == true);

            DeviceFilterButton.Content = $"Вибрано пристроїв: {count}";
        }

        // Отримання вибраних пристроїв
        private string[] GetSelectedDevices()
        {
            return DeviceFilterPanel.Children
                .OfType<CheckBox>()
                .Where(c => c.IsChecked == true)
                .Select(c => (string)c.Tag)
                .ToArray();
        }

        // Завантаження даних із PostgreSQL
        private async Task LoadHistoryAsync()
        {
            try
            {
                RefreshButton.IsEnabled = false;

                StatusText.Text = "Завантаження даних...";

                DateTime date = HistoryDate.SelectedDate ?? DateTime.Today;

                string[] selectedDevices = GetSelectedDevices();

                if (selectedDevices.Length == 0)
                {
                    HistoryGrid.ItemsSource = null;

                    StatusText.Text = "Не вибрано жодного пристрою";

                    return;
                }

                // Читання даних через LINQ
                var history = await databaseService.ReadHistoryAsync(date, selectedDevices);

                // Відображення даних у таблиці
                HistoryGrid.ItemsSource = history;

                StatusText.Text = history.Count == 0 ? "За вибрану дату записів немає" : $"Показано записів: {history.Count}";
            }
            catch (Exception ex)
            {
                HistoryGrid.ItemsSource = null;

                StatusText.Text = "Помилка завантаження даних: " + ex.Message;
            }
            finally
            {
                RefreshButton.IsEnabled = true;
            }
        }
        private void GraphButton_Click(object sender, RoutedEventArgs e)
        {
            // Отримуємо всі записи з таблиці історії
            var history = HistoryGrid.Items.OfType<HistoryRow>().ToList();

            // Перевіряємо наявність записів
            if (history.Count == 0)
            {
                MessageBox.Show("Немає даних для побудови графіка");

                return;
            }

            // Передаємо записи у вікно графіка
            GraphWindow graphWindow = new GraphWindow(history);

            graphWindow.Owner = this;

            graphWindow.Show();
        }

        private void TelegramSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            TelegramSettingsWindow settingsWindow = new();

            settingsWindow.Owner = this;

            settingsWindow.ShowDialog();
        }
    }
}
