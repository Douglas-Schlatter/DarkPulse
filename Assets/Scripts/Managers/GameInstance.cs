using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class GameInstance : MonoBehaviour, ILogable
{
    [SerializeField] protected GameInstanceLogger logger;
    [SerializeField] protected CloseEnemyCounter closeEnemyCounter;
    [SerializeField] private PlayerController player;

    [SerializeField] protected UnityEvent endSimulation = new UnityEvent();

    public UnityEvent EndSimulation => endSimulation;
    public int RunSurvived;
    public float RelicsPerMinute;
    public int TotalDamageTaken;
    public float DamageOnPlayerPerMinute;
    public float DistanceToClosestEnemyToPlayer = float.PositiveInfinity;
    public int EnemyCountCloseToPlayer;
    private int relicsDeliveredSinceLastLoss;
    private double timeSinceLastLoss;
    private double timeSinceCurrentRunStarted;

    private void Update()
    {
        timeSinceLastLoss += Time.deltaTime;
        timeSinceCurrentRunStarted += Time.deltaTime;
        UpdateRelicsPerMinute();
        UpdateChallengeMetrics();
    }

    private void Start()
    {
        if (closeEnemyCounter == null) closeEnemyCounter = FindObjectOfType<CloseEnemyCounter>();
        if (player == null) player = FindObjectOfType<PlayerController>();
        if (player != null) player.OnDamageTaken += RecordDamageTaken;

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

    public void RecordRelicDelivered()
    {
        RunSurvived++;
        relicsDeliveredSinceLastLoss++;
        UpdateRelicsPerMinute();
    }

    public void ResetRunTelemetryAfterLoss()
    {
        RunSurvived = 0;
        relicsDeliveredSinceLastLoss = 0;
        timeSinceLastLoss = 0d;
        RelicsPerMinute = 0f;
        ResetDamageTelemetryForNewRun();
    }


    /// <summary>Clears the damage count and rate when a new relic delivery run starts.</summary>
    public void ResetDamageTelemetryForNewRun()
    {
        TotalDamageTaken = 0;
        timeSinceCurrentRunStarted = 0d;
        DamageOnPlayerPerMinute = 0f;
    }

    private void RecordDamageTaken(int damageAmount)
    {
        TotalDamageTaken += damageAmount;
        UpdateDamagePerMinute();
    }

    /// <summary>Refreshes the live enemy proximity and damage-rate challenge metrics.</summary>
    private void UpdateChallengeMetrics()
    {
        if (closeEnemyCounter != null)
        {
            EnemyCountCloseToPlayer = closeEnemyCounter.GetCloseEnemyCount();
            var closestEnemy = closeEnemyCounter.GetClosestEnemy();
            if (closestEnemy.gameObject == null)
            {
                DistanceToClosestEnemyToPlayer = float.PositiveInfinity;
            }
            else
            {
                DistanceToClosestEnemyToPlayer = closestEnemy.distance;
            }
        }

        UpdateDamagePerMinute();
    }

    /// <summary>Calculates damage received per minute during the current delivery run.</summary>
    private void UpdateDamagePerMinute()
    {
        if (timeSinceCurrentRunStarted <= 0d)
        {
            DamageOnPlayerPerMinute = 0f;
            return;
        }

        DamageOnPlayerPerMinute = (float)(TotalDamageTaken * 60d / timeSinceCurrentRunStarted);
    }

    private void UpdateRelicsPerMinute()
    {
        if (timeSinceLastLoss <= 0d)
        {
            RelicsPerMinute = 0f;
            return;
        }

        RelicsPerMinute = (float)(relicsDeliveredSinceLastLoss * 60d / timeSinceLastLoss); // 60 vai pra cima pois esta dividindo o denominador (Multiplicação pelo Inverso)
    }

    public IReadOnlyDictionary<string, object> GetLoggableVariables()
    {
        return new Dictionary<string, object>
        {
            ["RunSurvived"] = RunSurvived,
            ["RelicsPerMinute"] = RelicsPerMinute,
            ["TotalDamageTaken"] = TotalDamageTaken,
            ["DamageOnPlayerPerMinute"] = DamageOnPlayerPerMinute,
            ["DistanceToClosestEnemyToPlayer"] = DistanceToClosestEnemyToPlayer,
            ["EnemyCountCloseToPlayer"] = EnemyCountCloseToPlayer
        };
    }

    private void OnDestroy()
    {
        if (player != null) player.OnDamageTaken -= RecordDamageTaken;
    }
}
