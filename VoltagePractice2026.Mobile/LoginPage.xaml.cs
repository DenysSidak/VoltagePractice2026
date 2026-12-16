using System;
using System.Net.Http;
using System.Threading.Tasks;
using VoltagePractice2026.Mobile.Services;

namespace VoltagePractice2026.Mobile;

public partial class LoginPage : ContentPage
{
    private readonly ApiService apiService = new();

    private bool sessionChecked;

    public LoginPage()
    {
        InitializeComponent();
    }

    // Перевірка збереженої авторизації
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (sessionChecked)
            return;

        sessionChecked = true;

        LoginButton.IsEnabled = false;

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        try
        {
            bool authorized = await apiService.RestoreSessionAsync();

            if (authorized && Window is not null)
            {
                Window.Page = new AppShell();
            }
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            LoginButton.IsEnabled = true;

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }

    // Авторизація за логіном та паролем
    private async void LoginButton_Clicked(object sender, EventArgs e)
    {
        string username = UsernameEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";

        ErrorLabel.IsVisible = false;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            ShowError("Введіть логін та пароль");

            return;
        }

        LoginButton.IsEnabled = false;

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        try
        {
            bool success = await apiService.LoginAsync(username, password);

            if (!success)
            {
                ShowError("Неправильний логін або пароль");

                return;
            }

            PasswordEntry.Text = "";

            if (Window is not null)
            {
                Window.Page = new AppShell();
            }
        }
        catch (HttpRequestException)
        {
            ShowError("Помилка підключення до сервера");
        }
        catch (TaskCanceledException)
        {
            ShowError("Сервер не відповідає");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            LoginButton.IsEnabled = true;

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }

    // Відображення помилки
    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
