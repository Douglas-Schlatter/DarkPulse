using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>Optionally samples ILogable components and writes their values to a CSV file.</summary>
public class GameInstanceLogger : MonoBehaviour
{
    public enum LogType
    {
        TrainingLog,
        DeployLog
    }

    // Logging is disabled by default. Enable this in the Inspector to save a CSV.
    [SerializeField] private bool log = false;
    [SerializeField] private LogType logType = LogType.TrainingLog;

    // Controls how often a sample is written; the default is ten samples per second.
    [SerializeField, Min(1)] private int sampleIntervalMilliseconds = 100;

    // GameInstance supplies the scene components that implement ILogable.
    private IReadOnlyList<ILogable> logables = Array.Empty<ILogable>();
    public static readonly string[] skillNames =
    {
        "PlayerShootAccuracy",
        "Score",
        "RunSurvived",
        "RelicsPerMinute"
    };

    public static readonly string[] skillSourceKeys =
    {
        "BotShooterController.currentBotAccuracy",
        "SpawnManager.currentScore",
        "GameInstance.RunSurvived",
        "GameInstance.RelicsPerMinute"
    };

    public static readonly string[] challengeNames =
    {
        "EnemyCountCurrentDifficulty",
        "DistanceToClosestEnemyToPlayer",
        "EnemyCountCloseToPlayer",
        "DamageOnPlayerPerMinute"
    };

    public static readonly string[] challengeSourceKeys =
    {
        "SpawnManager.currentDifficulty",
        "GameInstance.DistanceToClosestEnemyToPlayer",
        "GameInstance.EnemyCountCloseToPlayer",
        "GameInstance.DamageOnPlayerPerMinute"
    };

    /// <summary>
    /// Skill metrics by index: 0 PlayerShootAccuracy, 1 Score, 2 RunSurvived, 3 RelicsPerMinute.
    /// </summary>
    [Tooltip("PlayerShootAccuracy - 0\n Score - 1\n RunSurvived - 2\n RelicsPerMinute - 3")]
    public float[] skill = new float[4];

    /// <summary>
    /// Challenge metrics by index: 0 EnemyCountCurrentDifficulty, 1 DistanceToClosestEnemyToPlayer,
    /// 2 EnemyCountCloseToPlayer, 3 DamageOnPlayerPerMinute.
    /// </summary>
    [Tooltip("EnemyCountCurrentDifficulty -  0\n DistanceToClosestEnemyToPlayer - 1\n EnemyCountCloseToPlayer - 2\n DamageOnPlayerPerMinute - 3\n")]
    public float[] challenge = new float[4];
    private StreamWriter writer;
    private float elapsedMilliseconds;
    private bool closed;
    private GameManager gameManager;
    private AIDirectorAgent aiDirectorAgent;
    private int deploySimulationID;

    public void BeginLogging(IReadOnlyList<ILogable> sources)
    {
        logables = sources ?? Array.Empty<ILogable>();

        if (!log)
        {
            closed = true;
            return;
        }

        if (logType == LogType.DeployLog)
        {
            gameManager = FindObjectOfType<GameManager>();
            if (gameManager != null && gameManager.DeployTestMode)
            {
                EnsureDeployWriter();
            }
            else
            {
                closed = true;
            }
            return;
        }

        if (writer != null) return;

        // Keep the sources and create the destination folder before opening the file.
        string logDirectory = Path.Combine(Application.dataPath, "Logs");
        Directory.CreateDirectory(logDirectory);

        // Include milliseconds in the filename to reduce the chance of overwriting another run.
        string fileName = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture) + ".csv";
        string path = Path.Combine(logDirectory, fileName);
        writer = new StreamWriter(path, false, new UTF8Encoding(true));
        elapsedMilliseconds = 0f;
        closed = false;
    }

    private void Update()
    {
        RefreshSkillAndChallenge();

        if (writer == null || closed) return;

        if (logType == LogType.DeployLog)
        {
            if (gameManager == null) gameManager = FindObjectOfType<GameManager>();
            if (gameManager == null || !gameManager.DeployTestMode || gameManager.IsDeployTestResetting) return;
        }

        // Unscaled time keeps sampling active while game time is paused or slowed down.
        elapsedMilliseconds += Time.unscaledDeltaTime * 1000f;
        int interval = Mathf.Max(1, sampleIntervalMilliseconds);
        if (elapsedMilliseconds < interval) return;

        // Keep any time beyond this interval so small frame-time overshoots do not accumulate.
        elapsedMilliseconds %= interval;
        if (logType == LogType.DeployLog) WriteDeploySample(false);
        else WriteSample();
    }

    private void WriteSample()
    {
        SortedDictionary<string, string> values = CollectLoggedValues();

        for (int skillIndex = 0; skillIndex < skill.Length; skillIndex++)
        {
            skill[skillIndex] = ReadMetric(values, skillSourceKeys[skillIndex]);
            values["Skill." + skillNames[skillIndex]] = skill[skillIndex].ToString("R", CultureInfo.InvariantCulture);
        }

        for (int challengeIndex = 0; challengeIndex < challenge.Length; challengeIndex++)
        {
            challenge[challengeIndex] = ReadMetric(values, challengeSourceKeys[challengeIndex]);
            values["Challenge." + challengeNames[challengeIndex]] = challenge[challengeIndex].ToString("R", CultureInfo.InvariantCulture);
        }

        if (writer == null) return;

        string[] headers = values.Keys.ToArray();

        // Write column names once, then write each row in that same sorted order.
        if (writer.BaseStream.Length == 0)
        {
            writer.WriteLine(string.Join(",", headers.Select(EscapeCsv)));
        }

        writer.WriteLine(string.Join(",", headers.Select(key => EscapeCsv(values[key]))));
    }

    private SortedDictionary<string, string> CollectLoggedValues()
    {
        var values = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (ILogable source in logables)
        {
            if (source == null) continue;

            string sourceName = source.GetType().Name;
            foreach (var pair in source.GetLoggableVariables())
            {
                values[sourceName + "." + pair.Key] = ToCsvValue(pair.Value);
            }
        }

        return values;
    }

    private void RefreshSkillAndChallenge()
    {
        SortedDictionary<string, string> values = CollectLoggedValues();
        for (int skillIndex = 0; skillIndex < skill.Length; skillIndex++)
        {
            skill[skillIndex] = ReadMetric(values, skillSourceKeys[skillIndex]);
        }

        for (int challengeIndex = 0; challengeIndex < challenge.Length; challengeIndex++)
        {
            challenge[challengeIndex] = ReadMetric(values, challengeSourceKeys[challengeIndex]);
        }
    }

    private static float ReadMetric(SortedDictionary<string, string> values, string key)
    {
        if (!values.TryGetValue(key, out string value))
        {
            return 0f;
        }

        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float metric))
        {
            return metric;
        }

        return 0f;
    }

    public void CloseAndSave()
    {
        // EndSimulation and OnDestroy may both call this method, so ignore later calls.
        if (closed) return;
        closed = true;
        if (writer == null) return;

        // Capture the final training state before flushing buffered text and closing the file.
        if (logType == LogType.TrainingLog) WriteSample();
        writer.Flush();
        if (writer.BaseStream is FileStream fileStream)
        {
            fileStream.Flush(true);
        }
        writer.Dispose();
        writer = null;
    }

    /// <summary>Starts a deploy simulation row and lazily opens its dedicated CSV.</summary>
    public void BeginDeploySimulation(int simulationID)
    {
        if (!log || logType != LogType.DeployLog)
        {
            Debug.LogWarning("Deploy test CSV requires logging enabled and LogType set to DeployLog.", this);
            return;
        }
        gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null || !gameManager.DeployTestMode) return;

        EnsureDeployWriter();
        if (writer == null) return;

        deploySimulationID = simulationID;
        WriteDeploySample(false);
    }

    /// <summary>Records the death marker for the current deploy simulation.</summary>
    public void RecordDeployDeath(int simulationID)
    {
        if (!log || logType != LogType.DeployLog || writer == null) return;
        deploySimulationID = simulationID;
        WriteDeploySample(true);
    }

    /// <summary>Flushes and closes the deploy CSV after the requested test count.</summary>
    public void FinishDeployLog()
    {
        CloseAndSave();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void EnsureDeployWriter()
    {
        if (!log || writer != null || logType != LogType.DeployLog) return;
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null) return;

        string logDirectory = Path.Combine(Application.dataPath, "Logs\\DeployTests");
        Directory.CreateDirectory(logDirectory);
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture);
        string fileName = $"{gameManager.TargetTestDeploy}-N{Mathf.Max(1, gameManager.NumberOfTests)}-{timestamp}.csv";
        string path = Path.Combine(logDirectory, fileName);
        writer = new StreamWriter(path, false, new UTF8Encoding(true));
        writer.WriteLine("SimulationID,MomentOfDeath,SimulationTime,TargetDificulty,WaveInterval,CurrentEnemyLife,CurrenPlayerBotState,PlayerShootAccuracy,Score,RunsSurvived,RelicsPerMin,CurrentDifficulty,DistanceToClosestEnemy,EnemyCountCloseToPlayer,DmgOnPlayerPerMin,Skill,Challenge");
        elapsedMilliseconds = 0f;
        closed = false;
    }

    private void WriteDeploySample(bool momentOfDeath)
    {
        if (writer == null || gameManager == null) return;
        RefreshSkillAndChallenge();

        SpawnManager spawnManager = FindObjectOfType<SpawnManager>();
        if (aiDirectorAgent == null) aiDirectorAgent = FindObjectOfType<AIDirectorAgent>();
        BotController botController = gameManager.GetComponent<BotController>();
        if (botController == null)
        {
            botController = FindObjectOfType<BotController>();
        }

        string state = botController != null ? botController.CurrentBotState.ToString() : string.Empty;
        float[] currentSkill = new float[4];
        float[] currentChallenge = new float[4];
        float skillScore = 0f;
        float challengeScore = 0f;
        if (aiDirectorAgent != null && aiDirectorAgent.TryGetTelemetryAndScores(
                out float[] telemetrySkill,
                out float[] telemetryChallenge,
                out skillScore,
                out challengeScore))
        {
            currentSkill = telemetrySkill;
            currentChallenge = telemetryChallenge;
        }

        string[] values =
        {
            deploySimulationID.ToString(CultureInfo.InvariantCulture),
            momentOfDeath.ToString().ToLowerInvariant(),
            gameManager.DeploySimulationTime.ToString("F2", CultureInfo.InvariantCulture),
            spawnManager != null ? spawnManager.TargetDifficulty.ToString(CultureInfo.InvariantCulture) : "0",
            spawnManager != null ? spawnManager.WaveInterval.ToString("R", CultureInfo.InvariantCulture) : "0",
            spawnManager != null ? spawnManager.CurrentEnemyLife.ToString(CultureInfo.InvariantCulture) : "0",
            state,
            FormatCsvValue(currentSkill[0]),
            FormatCsvValue(currentSkill[1]),
            FormatCsvValue(currentSkill[2]),
            FormatCsvValue(currentSkill[3]),
            FormatCsvValue(currentChallenge[0]),
            FormatCsvValue(currentChallenge[1]),
            FormatCsvValue(currentChallenge[2]),
            FormatCsvValue(currentChallenge[3]),
            FormatCsvValue(skillScore),
            FormatCsvValue(challengeScore)
        };
        writer.WriteLine(string.Join(",", values));
        writer.Flush();
    }

    private static string ToCsvValue(object value)
    {
        if (value == null) return string.Empty;

        // Invariant formatting keeps decimal numbers consistent across computer locales.
        if (value is IFormattable formattable)
        {
            return formattable.ToString(null, CultureInfo.InvariantCulture);
        }

        return value.ToString();
    }

    private static string FormatCsvValue(float value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    private static string EscapeCsv(string value)
    {
        if (value == null) return string.Empty;

        // CSV requires special characters to be quoted, and embedded quotes to be doubled.
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private void OnDestroy()
    {
        // Fallback cleanup if the simulation ends without invoking EndSimulation.
        CloseAndSave();
    }
}




