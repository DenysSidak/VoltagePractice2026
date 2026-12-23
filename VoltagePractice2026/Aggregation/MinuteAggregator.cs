using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Aggregation;

public class MinuteAggregator
{
    private readonly object sync = new();

    private Dictionary<string, Stack<double[]>> buffer = new();

    // Отримання параметрів за допомогою рефлексії
    private static readonly PropertyInfo[] parameters = typeof(NetworkAnalizerState)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(double)
                     && p.CanRead
                     && p.GetIndexParameters().Length == 0)
            .ToArray();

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

                // Отримання значень усіх параметрів(рефлексія)
                double[] values = parameters
                    .Select(p => (double)p.GetValue(node.Value)!)
                    .ToArray();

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

                string parameterName = parameters[i].Name;

                bool isEnergy =
                    parameterName == nameof(NetworkAnalizerState.Active_Energy_Received_Out_OF_Load) ||
                    parameterName == nameof(NetworkAnalizerState.Active_Energy_Delivered_Into_Load);

                double value = isEnergy ? values[0] : values.Average();

                measurements.Add(new Measurement
                {
                    DeviceName = node.Key,

                    ParameterName = parameters[i].Name,

                    Value = value,

                    RecordedAt = recordedAt
                });
            }
        }

        return measurements;
    }
}