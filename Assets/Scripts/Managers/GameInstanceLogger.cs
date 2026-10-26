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
    // Logging is disabled by default. Enable this in the Inspector to save a CSV.
    [SerializeField] private bool log = false;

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

    public void BeginLogging(IReadOnlyList<ILogable> sources)
    {
        logables = sources ?? Array.Empty<ILogable>();

        if (!log)
        {
            closed = true;
            return;
        }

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

        // Unscaled time keeps sampling active while game time is paused or slowed down.
        elapsedMilliseconds += Time.unscaledDeltaTime * 1000f;
        int interval = Mathf.Max(1, sampleIntervalMilliseconds);
        if (elapsedMilliseconds < interval) return;

        // Keep any time beyond this interval so small frame-time overshoots do not accumulate.
        elapsedMilliseconds %= interval;
        WriteSample();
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

        // Capture the final state before flushing buffered text and closing the file.
        WriteSample();
        writer.Flush();
        writer.Dispose();
        writer = null;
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




