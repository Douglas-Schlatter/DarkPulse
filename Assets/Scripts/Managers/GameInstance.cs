using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class GameInstance : MonoBehaviour
{
    [SerializeField] protected GameInstanceLogger logger;
    [SerializeField] protected UnityEvent endSimulation = new UnityEvent();

    public UnityEvent EndSimulation => endSimulation;

    private void Start()
    {
        if (logger == null) logger = GetComponent<GameInstanceLogger>();
        if (logger == null)
        {
            Debug.LogError("GameInstance requires a GameInstanceLogger on the same GameObject.", this);
            return;
        }

        logger.BeginLogging(GetLogableClasses());
        endSimulation.AddListener(logger.CloseAndSave);
    }

    /// <summary>Finds active scene components that implement ILogable.</summary>
    public List<ILogable> GetLogableClasses()
    {
        var logables = new List<ILogable>();
        foreach (MonoBehaviour component in FindObjectsOfType<MonoBehaviour>())
        {
            if (component is ILogable logable) logables.Add(logable);
        }
        return logables;
    }

    public void FinishSimulation()
    {
        endSimulation.Invoke();
    }
}
