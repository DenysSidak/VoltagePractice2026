using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using VoltagePractice2026.Database;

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

        // Завантаження вікна
        private async void HistoryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        // Натискання кнопки "Оновити"
        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        // Вибір або скасування вибору всіх пристроїв
        private void SelectAllDevices_Click(object sender, RoutedEventArgs e)
        {
            foreach (var checkBox in DeviceFilterPanel.Children.OfType<CheckBox>())
            {
                checkBox.IsChecked = SelectAllDevices.IsChecked;
            }

            UpdateDeviceCount();
        }

        // Натискання галочки окремого пристрою
        private void DeviceCheckBox_Click(object sender, RoutedEventArgs e)
        {
            SelectAllDevices.IsChecked = DeviceFilterPanel.Children.OfType<CheckBox>().All(c => c.IsChecked == true);

            UpdateDeviceCount();
        }

        // Оновлення кількості вибраних пристроїв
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

                // Вибрана дата
                DateTime date = HistoryDate.SelectedDate ?? DateTime.Today;

                // Вибрані пристрої
                string[] selectedDevices = GetSelectedDevices();

                // Перевірка вибраних пристроїв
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
    }
}
