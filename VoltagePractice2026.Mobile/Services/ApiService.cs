using System.Net.Http.Json;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Mobile.Services;

public class ApiService
{
    private static readonly HttpClient client = new()
    {
        BaseAddress = new Uri("http://10.0.2.2:5050/"),
        Timeout = TimeSpan.FromSeconds(5)
    };

    public async Task<bool> CheckConnectionAsync()
    {
        using var response = await client.GetAsync("api/status");

        return response.IsSuccessStatusCode;
    }

    public async Task<List<string>> GetDevicesAsync()
    {
        return await client.GetFromJsonAsync<List<string>>("api/devices") ?? new();
    }

    public async Task<Dictionary<string, NetworkAnalyzerDto>>
        GetCurrentAsync()
    {
        return await client.GetFromJsonAsync<Dictionary<string, NetworkAnalyzerDto>>("api/current") ?? new();
    }
}
