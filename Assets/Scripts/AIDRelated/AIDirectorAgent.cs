using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

/// <summary>Observes player skill and game challenge, then adjusts the spawn director.</summary>
public class AIDirectorAgent : Agent
{
    [SerializeField] private AIDListener aidListener;
    [SerializeField, Min(0.1f)] private float decisionIntervalSeconds = 5f;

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
        //Vector sensor é o que o ML Agent ve de input nele
        //Acabei de perceber que o que ele ve nao necessariamente precisa fazer parte da função de recompensa mas acho que ja to fazendo isso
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
        if (TryGetTelemetry(out float[] skill, out float[] challenge))
        {
            float skillScore = CalculateSkill(skill);
            float challengeScore = CalculateChallenge(challenge);
            SetReward(-Mathf.Abs(challengeScore - skillScore));
        }
        else
        {
            SetReward(0f);
        }

        if (aidListener == null || actions.DiscreteActions.Length < 3)
        {
            return;
        }
        //Revisar como ele esta agindo na resposta aqui

        int difficultyAction = Mathf.Clamp(actions.DiscreteActions[0], 0, 2);
        int waveIntervalAction = Mathf.Clamp(actions.DiscreteActions[1], 0, 2);
        int enemyHealthAction = Mathf.Clamp(actions.DiscreteActions[2], 0, 2);

        float[] alterations =
        {
            difficultyAction - 1,
            (waveIntervalAction - 1) * 5f,
            enemyHealthAction - 1
        };

        aidListener.ReceiveAlteration(alterations);
    }

    /// <summary>Uses neutral actions when running without a trainer or trained model.</summary>
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActions = actionsOut.DiscreteActions;
        for (int actionIndex = 0; actionIndex < discreteActions.Length; actionIndex++)
        {
            discreteActions[actionIndex] = 1;
        }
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
