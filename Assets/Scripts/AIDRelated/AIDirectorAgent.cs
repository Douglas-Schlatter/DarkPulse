using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

/// <summary>Observes player skill and game challenge, then adjusts the spawn director.</summary>
public class AIDirectorAgent : Agent
{
    [SerializeField] private AIDListener aidListener;
    [SerializeField, Min(0.1f)] private float decisionIntervalSeconds = 5f;

    [Header("Target difficulty range")]
    [SerializeField] private int minTargetDifficulty = 1;
    [SerializeField] private int maxTargetDifficulty = 35;

    [Header("Wave interval range")]
    [SerializeField] private float minTimeBetweenWaves = 2f;
    [SerializeField] private float maxTimeBetweenWaves = 90f;

    [Header("Runtime enemy life range")]
    [SerializeField] private int minRuntimeEnemyLife = 1;
    [SerializeField] private int maxRuntimeEnemyLife = 10;

    [Header("Skill weights")]
    [SerializeField] private float skillAccuracyWeight = 1f;
    [SerializeField] private float skillScoreWeight = 1f;
    [SerializeField] private float skillRunsSurvivedWeight = 1f;
    [SerializeField] private float skillRelicsPerMinuteWeight = 1f;

    [Header("Challenge weights")]
    [SerializeField] private float challengeDifficultyWeight = 1f;
    [SerializeField] private float challengeDamageWeight = 1f;
    [SerializeField] private float challengeClosestEnemyWeight = 1f;
    [SerializeField] private float challengeNearbyEnemiesWeight = 1f;

    public override void Initialize()
    {
        base.Initialize();

        if (aidListener == null)
        {
            aidListener = GetComponent<AIDListener>();
        }

        if (aidListener == null)
        {
            aidListener = FindObjectOfType<AIDListener>();
        }

        if (aidListener == null)
        {
            Debug.LogError("AIDirectorAgent requires an AIDListener in the scene.", this);
            return;
        }

        float decisionInterval = Mathf.Max(0.1f, decisionIntervalSeconds);
        InvokeRepeating(nameof(RequestDirectorDecision), decisionInterval, decisionInterval);
    }

    /// <summary>Randomizes the director-controlled values at the start of a new simulation episode.</summary>
    public void RandomizeInitialValues()
    {
        if (aidListener == null)
        {
            Debug.LogWarning("Cannot randomize AID values because AIDListener is missing.", this);
            return;
        }

        int targetMin = Mathf.Min(minTargetDifficulty, maxTargetDifficulty);
        int targetMax = Mathf.Max(minTargetDifficulty, maxTargetDifficulty);
        int lifeMin = Mathf.Min(minRuntimeEnemyLife, maxRuntimeEnemyLife);
        int lifeMax = Mathf.Max(minRuntimeEnemyLife, maxRuntimeEnemyLife);

        float waveMin = Mathf.Min(minTimeBetweenWaves, maxTimeBetweenWaves);
        float waveMax = Mathf.Max(minTimeBetweenWaves, maxTimeBetweenWaves);
        int waveMinHundredths = Mathf.CeilToInt(waveMin * 100f);
        int waveMaxHundredths = Mathf.FloorToInt(waveMax * 100f);
        int waveHundredths = waveMaxHundredths >= waveMinHundredths
            ? UnityEngine.Random.Range(waveMinHundredths, waveMaxHundredths + 1)
            : Mathf.RoundToInt((waveMin + waveMax) * 50f);

        int targetDifficulty = UnityEngine.Random.Range(targetMin, targetMax + 1);
        float timeBetweenWaves = waveHundredths / 100f;
        int enemyLife = UnityEngine.Random.Range(lifeMin, lifeMax + 1);

        Debug.Log($"AID episode-start values: TargetDifficulty={targetDifficulty}, TimeBetweenWaves={timeBetweenWaves:F2}, EnemyLife={enemyLife}.", this);
        aidListener.ReceiveAlteration(new float[]
        {
            targetDifficulty,
            timeBetweenWaves,
            enemyLife
        });
    }

    /// <summary>Collects the four normalized skill and four normalized challenge metrics.</summary>
    public override void CollectObservations(VectorSensor sensor)
    {
        if (!TryGetTelemetry(out float[] skill, out float[] challenge))
        {
            for (int observationIndex = 0; observationIndex < 8; observationIndex++)
            {
                sensor.AddObservation(0f);
            }

            return;
        }

        //pedir pra ele explicar isso aqui 
        //Vector sensor � o que o ML Agent ve de input nele
        //Acabei de perceber que o que ele ve nao necessariamente precisa fazer parte da fun��o de recompensa mas acho que ja to fazendo isso
        sensor.AddObservation(Normalize(skill[0]));
        sensor.AddObservation(Normalize(skill[1] / 100f));
        sensor.AddObservation(Normalize(skill[2] / 10f));
        sensor.AddObservation(Normalize(skill[3]));

        sensor.AddObservation(Normalize(challenge[0] / 50f));
        sensor.AddObservation(GetClosestEnemyProximity(challenge[1]));
        sensor.AddObservation(Normalize(challenge[2] / 20f));
        sensor.AddObservation(Normalize(challenge[3] / 5f));
    }

    /// <summary>Computes the balance reward and applies the selected director adjustments.</summary>
    public override void OnActionReceived(ActionBuffers actions)
    {
        float reward;
        if (TryGetTelemetry(out float[] skill, out float[] challenge))
        {
            float skillScore = CalculateSkill(skill);
            float challengeScore = CalculateChallenge(challenge);
            reward = -Mathf.Abs(challengeScore - skillScore);
        }
        else
        {
            reward = 0f;
        }
        SetReward(reward);
        Debug.Log($"AID reward calculated: {reward:F4}.", this);

        var continuousActions = actions.ContinuousActions;
        if (continuousActions.Length < 3)
        {
            Debug.Log($"AID actions received: {continuousActions.Length} continuous action(s); fewer than 3, so no values were converted.", this);
            return;
        }

        float targetDifficultyPercentage = NormalizeAction(actions.ContinuousActions[0]);
        float timeBetweenWavesPercentage = NormalizeAction(actions.ContinuousActions[1]);
        float enemyHealthPercentage = NormalizeAction(actions.ContinuousActions[2]);

        float[] alterations =
        {
            Mathf.FloorToInt(Mathf.Lerp(minTargetDifficulty, maxTargetDifficulty, targetDifficultyPercentage)),
            Mathf.Round(Mathf.Lerp(minTimeBetweenWaves, maxTimeBetweenWaves, timeBetweenWavesPercentage) * 100f) / 100f, // Round the wave interval to two decimal places (.00 precision).
            Mathf.FloorToInt(Mathf.Lerp(minRuntimeEnemyLife, maxRuntimeEnemyLife, enemyHealthPercentage))
        };

        Debug.Log(
            $"AID actions received: raw=[{continuousActions[0]:F4}, {continuousActions[1]:F4}, {continuousActions[2]:F4}], " +
            $"converted=[TargetDifficulty={(int)alterations[0]}, TimeBetweenWaves={alterations[1]:F2}, EnemyLife={(int)alterations[2]}].",
            this);

        if (aidListener == null)
        {
            return;
        }

        aidListener.ReceiveAlteration(alterations);
    }

    /// <summary>Chooses the midpoint of each configured range when running without a trainer or model.</summary>
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        /*
         //OLD Code, can interfear with other executions, better to let it be commented
        
        
        var continuousActions = actionsOut.ContinuousActions;
        for (int actionIndex = 0; actionIndex < continuousActions.Length; actionIndex++)
        {
            continuousActions[actionIndex] = 0f;
        }
         */

    }

    private static float NormalizeAction(float action)
    {
        if (float.IsNaN(action) || float.IsInfinity(action))
        {
            return 0f;
        }

        return Mathf.Clamp01((action + 1f) * 0.5f);
    }

    private void RequestDirectorDecision()
    {
        RequestDecision();
    }

    private bool TryGetTelemetry(out float[] skill, out float[] challenge)
    {
        skill = null;
        challenge = null;

        if (aidListener == null)
        {
            return false;
        }

        float[] skillValues = null;
        float[] challengeValues = null;
        aidListener.GetTelemetry((receivedSkill, receivedChallenge) =>
        {
            skillValues = receivedSkill;
            challengeValues = receivedChallenge;
        });

        skill = skillValues;
        challenge = challengeValues;
        return skill != null && skill.Length >= 4 && challenge != null && challenge.Length >= 4;
    }

    /// <summary>Provides the telemetry vectors and weighted scores currently used by the reward calculation.</summary>
    public bool TryGetTelemetryAndScores(
        out float[] skill,
        out float[] challenge,
        out float skillScore,
        out float challengeScore)
    {
        skillScore = 0f;
        challengeScore = 0f;

        if (!TryGetTelemetry(out skill, out challenge))
        {
            return false;
        }

        skillScore = CalculateSkill(skill);
        challengeScore = CalculateChallenge(challenge);
        return true;
    }

    private float CalculateSkill(float[] skill)
    {
        //TODO checar se ele esta de fato calculando isso certo
        float accuracy = Normalize(skill[0]);
        float score = Normalize(skill[1] / 100f);
        float runsSurvived = Normalize(skill[2] / 10f);
        float relicsPerMinute = Normalize(skill[3]);

        return skillAccuracyWeight * accuracy +
               skillScoreWeight * score +
               skillRunsSurvivedWeight * runsSurvived +
               skillRelicsPerMinuteWeight * relicsPerMinute;
    }

    private float CalculateChallenge(float[] challenge)
    {
        //TODO checar se ele esta de fato calculando isso certo
        float difficulty = Normalize(challenge[0] / 50f);
        float damagePerMinute = Normalize(challenge[3] / 5f);
        float challengeScore = challengeDifficultyWeight * difficulty +
                               challengeDamageWeight * damagePerMinute;

        if (challenge[2] <= 0f)
        {
            return challengeScore;
        }

        float closestEnemyProximity = GetClosestEnemyProximity(challenge[1]);
        float nearbyEnemies = Normalize(challenge[2] / 20f);

        challengeScore += challengeClosestEnemyWeight * closestEnemyProximity;
        challengeScore += challengeNearbyEnemiesWeight * nearbyEnemies;
        return challengeScore;
    }

    private static float GetClosestEnemyProximity(float distance)
    {
        if (float.IsNaN(distance) || float.IsInfinity(distance) || distance < 0f)
        {
            return 0f;
        }

        return 1f / (distance + 1f);
    }

    private static float Normalize(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0f;
        }

        return Mathf.Clamp01(value);
    }
}
