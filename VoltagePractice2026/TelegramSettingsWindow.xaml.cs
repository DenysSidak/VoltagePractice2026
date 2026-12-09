using System;
using System.Windows;
using VoltagePractice2026.Telegram;

namespace VoltagePractice2026
{
    public partial class TelegramSettingsWindow : Window
    {
        public TelegramSettingsWindow()
        {
            InitializeComponent();

            try
            {
                LoadUsers();
            }
            catch (Exception ex)
            {
                StatusText.Text = "Помилка: " + ex.Message;
            }
        }

        // Завантаження дозволених користувачів
        private void LoadUsers()
        {
            var users = TelegramAccessStore.GetUsers();

            UsersList.ItemsSource = users;

            StatusText.Text = $"Користувачів із доступом: {users.Length}";
        }

        // Додавання користувача
        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            // Перевірка введеного ID
            if (!long.TryParse(UserIdTextBox.Text, out long userId) || userId <= 0)
            {
                MessageBox.Show("Введіть правильний Telegram ID");

                return;
            }

            try
            {
                bool added = TelegramAccessStore.AddUser(userId);

                if (!added)
                {
                    MessageBox.Show("Цей користувач уже має доступ");

                    return;
                }

                // Очищення поля введення
                UserIdTextBox.Clear();

                // Оновлення списку
                LoadUsers();
            }
            catch (Exception ex)
            {
                StatusText.Text = "Помилка: " + ex.Message;
            }
        }

        // Видалення користувача
        private void RemoveUser_Click(object sender, RoutedEventArgs e)
        {
            // Перевірка вибраного елемента
            if (UsersList.SelectedItem is not long userId)
            {
                MessageBox.Show("Виберіть користувача");

                return;
            }

            // Підтвердження видалення
            var result = MessageBox.Show(
                $"Забрати доступ у користувача {userId}?",
                "Видалення користувача",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                TelegramAccessStore.RemoveUser(userId);

                LoadUsers();
            }
            catch (Exception ex)
            {
                StatusText.Text = "Помилка: " + ex.Message;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
