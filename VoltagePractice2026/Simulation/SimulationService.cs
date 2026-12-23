using System;
using System.Diagnostics;
using System.IO;

namespace VoltagePractice2026.Simulation;

public class SimulationService : IDisposable
{
    private Process? process;

    public bool IsRunning => process != null && !process.HasExited;

    public void Start()
    {
        if (IsRunning)
            return;

        process?.Dispose();
        process = null;

        string scriptPath = Path.Combine(AppContext.BaseDirectory, "Simulation", "EnergySimulation_TCP.ps1");

        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException("Не знайдено скрипт симуляції.", scriptPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",

            UseShellExecute = false,

            CreateNoWindow = true,

            WorkingDirectory = AppContext.BaseDirectory
        };

        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-ExecutionPolicy");
        startInfo.ArgumentList.Add("Bypass");
        startInfo.ArgumentList.Add("-File");
        startInfo.ArgumentList.Add(scriptPath);

        process = Process.Start(startInfo) ?? throw new InvalidOperationException("Не вдалося запустити симуляцію.");
    }

    public void Stop()
    {
        if (process == null)
            return;

        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // Процес уже завершився
        }
        finally
        {
            process.Dispose();
            process = null;
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
