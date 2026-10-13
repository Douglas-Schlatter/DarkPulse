using System.Collections.Generic;
using UnityEngine;
using System;

public class SimulationManager : MonoBehaviour, ILogable
{
    public double TimeSinceStartSimulation;

    private void Update()
    {
        TimeSinceStartSimulation += Time.deltaTime;

        TimeSinceStartSimulation = Math.Round(TimeSinceStartSimulation, 2);
    }

    public IReadOnlyDictionary<string, object> GetLoggableVariables()
    {
        return new Dictionary<string, object>
        {
            ["TimeSinceStartSimulation"] = TimeSinceStartSimulation
        };
    }
}
