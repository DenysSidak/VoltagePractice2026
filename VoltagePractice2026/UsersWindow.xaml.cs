using System;
using System.Threading.Tasks;
using System.Windows;
using VoltagePractice2026.Database;
using VoltagePractice2026.Models;

namespace VoltagePractice2026;

public partial class UsersWindow : Window
{
    private readonly UserService userService = new();

    public UsersWindow()
    {
        InitializeComponent();
    }

    private async void UsersWindow_Loaded(
        object sender, RoutedEventArgs e)
    {
        await ExecuteAsync(LoadUsersAsync);
    }

    private async Task LoadUsersAsync()
    {
        var users = await userService.GetUsersAsync();

        UsersGrid.ItemsSource = users;

        StatusText.Text =
            $"Кількість користувачів: {users.Count}";
    }

    // Створення користувача
    private async void CreateButton_Click(
        object sender, RoutedEventArgs e)
    {
        await ExecuteAsync(async () =>
        {
            await userService.CreateUserAsync(
                UsernameBox.Text,
                PasswordInput.Password);

            UsernameBox.Clear();
            PasswordInput.Clear();

            await LoadUsersAsync();
        });
    }

    // Оновлення таблиці
    private async void RefreshButton_Click(
        object sender, RoutedEventArgs e)
    {
        await ExecuteAsync(LoadUsersAsync);
    }

    // Розблокування
    private async void ActivateButton_Click(
        object sender, RoutedEventArgs e)
    {
        await ChangeStatusAsync(true);
    }

    // Блокування
    private async void BlockButton_Click(
        object sender, RoutedEventArgs e)
    {
        await ChangeStatusAsync(false);
    }

    private async Task ChangeStatusAsync(bool isActive)
    {
        if (UsersGrid.SelectedItem is not User user)
        {
            StatusText.Text = "Виберіть користувача";
            return;
        }

        await ExecuteAsync(async () =>
        {
            await userService.SetActiveAsync(
                user.Id, isActive);

            await LoadUsersAsync();
        });
    }

    // Видалення користувача
    private async void DeleteButton_Click(
        object sender, RoutedEventArgs e)
    {
        if (UsersGrid.SelectedItem is not User user)
        {
            StatusText.Text = "Виберіть користувача";
            return;
        }

        var result = MessageBox.Show(
            this,
            $"Видалити користувача {user.Username}?",
            "Підтвердження",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        await ExecuteAsync(async () =>
        {
            await userService.DeleteUserAsync(user.Id);

            await LoadUsersAsync();
        });
    }

    // Виконання операцій та обробка помилок
    private async Task ExecuteAsync(Func<Task> action)
    {
        MainGrid.IsEnabled = false;

        try
        {
            await action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                ex.Message,
                "Помилка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            MainGrid.IsEnabled = true;
        }
    }
}
