using System;
using System.Collections.Generic;
using System.Text;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Aggregation;

public class MinuteAggregator
{
    private readonly Dictionary<string, List<NetworkAnalizerState>> buffer = new();

    public void AddMeasurements(IReadOnlyDictionary<string, NetworkAnalizerState> data)
    {
        foreach (var node in data)
        {
            if (!buffer.ContainsKey(node.Key))
            {
                buffer[node.Key] = new List<NetworkAnalizerState>();
            }

            buffer[node.Key].Add(node.Value);
        }
    }
}