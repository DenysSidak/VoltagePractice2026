using System;
using System.Collections.Generic;
using System.Linq;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Aggregation;

public class MinuteAggregator
{
    private readonly object sync = new();

    private Dictionary<string, Stack<double[]>> buffer = new();

    // Назви параметрів та способи отримання їх значень
    private static readonly
        (string Name, Func<NetworkAnalizerState, double> Read)[]
        parameters =
    {
        (nameof(NetworkAnalizerState.Current_A),
            s => s.Current_A),

        (nameof(NetworkAnalizerState.Current_B),
            s => s.Current_B),

        (nameof(NetworkAnalizerState.Current_C),
            s => s.Current_C),

        (nameof(NetworkAnalizerState.Voltage_A_B),
            s => s.Voltage_A_B),

        (nameof(NetworkAnalizerState.Voltage_B_C),
            s => s.Voltage_B_C),

        (nameof(NetworkAnalizerState.Voltage_C_A),
            s => s.Voltage_C_A),

        (nameof(NetworkAnalizerState.Voltage_A_N),
            s => s.Voltage_A_N),

        (nameof(NetworkAnalizerState.Voltage_B_N),
            s => s.Voltage_B_N),

        (nameof(NetworkAnalizerState.Voltage_C_N),
            s => s.Voltage_C_N),

        (nameof(NetworkAnalizerState.Active_Power_Total),
            s => s.Active_Power_Total),

        (nameof(NetworkAnalizerState.Reactive_Power_Total),
            s => s.Reactive_Power_Total),

        (nameof(NetworkAnalizerState.Apparent_Power_Total),
            s => s.Apparent_Power_Total),

        (nameof(NetworkAnalizerState.Power_Factor_Total),
            s => s.Power_Factor_Total),

        (nameof(NetworkAnalizerState.Frequency),
            s => s.Frequency),

        (nameof(NetworkAnalizerState.Active_Energy_Received_Out_OF_Load),
            s => s.Active_Energy_Received_Out_OF_Load),

        (nameof(NetworkAnalizerState.Active_Energy_Delivered_Into_Load),
            s => s.Active_Energy_Delivered_Into_Load)
    };

    // Накопичення вимірювань
    public void AddMeasurements(IReadOnlyDictionary<string, NetworkAnalizerState> data)
    {
        lock (sync)
        {
            foreach (var node in data)
            {
                if (!buffer.TryGetValue(node.Key, out var stack))
                {
                    stack = new Stack<double[]>();

                    buffer[node.Key] = stack;
                }

                // Створюємо копію всіх 16 значень
                double[] values = parameters.Select(p => p.Read(node.Value)).ToArray();

                stack.Push(values);
            }
        }
    }

    // Обчислення середніх значень та оновлення буфера
    public List<Measurement> DrainAverages()
    {
        Dictionary<string, Stack<double[]>> batch;

        DateTime recordedAt;

        lock (sync)
        {
            batch = buffer;

            buffer = new();

            recordedAt = DateTime.UtcNow;
        }

        var measurements = new List<Measurement>();

        foreach (var node in batch)
        {
            if (node.Value.Count == 0)
                continue;

            for (int i = 0; i < parameters.Length; i++)
            {
                double[] values = node.Value
                    .Select(sample => sample[i])
                    .Where(double.IsFinite)
                    .ToArray();

                if (values.Length == 0)
                    continue;

                double average = values.Average();

                measurements.Add(new Measurement
                {
                    DeviceName = node.Key,

                    ParameterName = parameters[i].Name,

                    Value = average,

                    RecordedAt = recordedAt
                });
            }
        }

        return measurements;
    }
}
