using System;
using UnityEngine;

public class AIDListener : MonoBehaviour
{
    [SerializeField] private GameInstanceLogger gameInstanceLogger;
    [SerializeField] private SpawnManager spawnManager;

    private void Awake()
    {
        if (gameInstanceLogger == null) gameInstanceLogger = FindObjectOfType<GameInstanceLogger>();
        if (spawnManager == null) spawnManager = FindObjectOfType<SpawnManager>();
    }

    /// <summary>Returns the current skill and challenge telemetry in that order.</summary>
    public void GetTelemetry(Action<float[], float[]> response)
    {
        if (response == null)
        {
            Debug.LogWarning("AIDListener received a telemetry request without a response callback.", this);
            return;
        }

        if (gameInstanceLogger == null)
        {
            Debug.LogError("AIDListener cannot provide telemetry because GameInstanceLogger was not found.", this);
            return;
        }

        response((float[])gameInstanceLogger.skill.Clone(), (float[])gameInstanceLogger.challenge.Clone());
    }

    /// <summary>Applies [target difficulty, wave interval, enemy health] deltas.</summary>
    public void ReceiveAlteration(float[] alterations)
    {
        if (alterations == null || alterations.Length != 3)
        {
            Debug.LogWarning("AIDListener expected exactly three alteration values.", this);
            return;
        }

        if (spawnManager == null)
        {
            Debug.LogError("AIDListener cannot apply alterations because SpawnManager was not found.", this);
            return;
        }

        if (float.IsNaN(alterations[0]) || float.IsInfinity(alterations[0]) ||
            float.IsNaN(alterations[1]) || float.IsInfinity(alterations[1]) ||
            float.IsNaN(alterations[2]) || float.IsInfinity(alterations[2]))
        {
            Debug.LogWarning("AIDListener ignored alteration values that are not finite numbers.", this);
            return;
        }

        if (alterations[0] % 1f != 0f || alterations[2] % 1f != 0f) // maybe remove this for now
        {
            Debug.LogWarning("Target difficulty and enemy health alterations must be whole numbers.", this);
            return;
        }

        spawnManager.UpdateTargetDifficulty((int)alterations[0]);
        spawnManager.UpdateWaveInterval(alterations[1]);
        spawnManager.UpdateEnemyHealth((int)alterations[2]);
    }

}
