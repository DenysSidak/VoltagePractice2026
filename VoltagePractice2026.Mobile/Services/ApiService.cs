using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using VoltagePractice2026.Models;
using Microsoft.Maui.Storage;
using System.Net.Security;
using System.Security.Cryptography;
using Microsoft.Maui.Devices;

namespace VoltagePractice2026.Mobile.Services;

public class ApiService
{
    private static readonly HttpClient client = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        if (DeviceInfo.Current.DeviceType == DeviceType.Physical)
        {
            return new HttpClient
            {
                BaseAddress = new Uri("https://bohdanv15.taild57b45.ts.net/"),

                Timeout = TimeSpan.FromSeconds(10)
            };
        }

        var handler = new HttpClientHandler();

#if DEBUG
        handler.ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
            {
                if (certificate == null)
                    return false;

                if (errors != SslPolicyErrors.None && errors != SslPolicyErrors.RemoteCertificateChainErrors)
                    return false;

                if (DateTime.Now < certificate.NotBefore || DateTime.Now > certificate.NotAfter)
                    return false;

                string hash = certificate.GetCertHashString(HashAlgorithmName.SHA256);

                return string.Equals(hash, "7D9D3317AE8006059C89B81E75FE5A1FF42C89EDC77A995CFAC07DB597433167", StringComparison.OrdinalIgnoreCase);
            };
#endif

        return new HttpClient(handler)
        {
            BaseAddress = new Uri("https://10.0.2.2:5051/"),
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    private static string? accessToken;

    private const string TokenKey = "access_token";

    // Авторизація
    public async Task<bool> LoginAsync(string username, string password)
    {
        accessToken = null;

        using var response = await client.PostAsJsonAsync("api/login",
            new
            {
                Username = username,
                Password = password
            });

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;

        if ((int)response.StatusCode == 429)
        {
            throw new Exception("Забагато спроб входу. Спробуйте через хвилину.");
        }

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

        if (string.IsNullOrWhiteSpace(result?.Token))
            return false;

        await SecureStorage.Default.SetAsync(TokenKey, result.Token);

        accessToken = result.Token;

        return true;
    }

    // Запит із токеном
    private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        using var response = await client.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }

    // Перевірка підключення
    public async Task<bool> CheckConnectionAsync()
    {
        try
        {
            await GetAsync<object>("api/status");

            return true;
        }
        catch
        {
            return false;
        }
    }

    // Список пристроїв
    public async Task<List<string>> GetDevicesAsync()
    {
        return await GetAsync<List<string>>("api/devices") ?? new();
    }

    // Поточні показники
    public async Task<Dictionary<string, NetworkAnalyzerDto>>
        GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        return await GetAsync<
            Dictionary<string, NetworkAnalyzerDto>>("api/current", cancellationToken) ?? new();
    }

    // Історія вимірювань
    public async Task<List<HistoryRow>> GetHistoryAsync(DateTime date, string? device = null)
    {
        string url = $"api/history?date={date:yyyy-MM-dd}";

        if (!string.IsNullOrEmpty(device))
        {
            url += $"&device={Uri.EscapeDataString(device)}";
        }

        return await GetAsync<List<HistoryRow>>(url) ?? new();
    }

    public void ClearSession()
    {
        accessToken = null;

        SecureStorage.Default.Remove(TokenKey);
    }

    private sealed class LoginResponse
    {
        public LoginResponse() { }

        public string Token { get; set; } = "";
    }

    public async Task<bool> RestoreSessionAsync()
    {
        try
        {
            accessToken = await SecureStorage.Default.GetAsync(TokenKey);

            if (string.IsNullOrEmpty(accessToken))
                return false;

            await GetAsync<object>("api/status");

            return true;
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            ClearSession();

            return false;
        }
        catch
        {
            accessToken = null;

            return false;
        }
    }

    public async Task<bool> LogoutAsync()
    {
        string? token = accessToken;

        ClearSession();

        if (string.IsNullOrEmpty(token))
            return true;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/logout");

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await client.SendAsync(request);

            return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Unauthorized;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }
}
