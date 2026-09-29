using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "BotData", menuName = "Scriptable Objects/BotData")]
public class BotData : PlayerData
{
    public enum BotExperience
    {
        Rookie, Intermiediary, Advanced
    }

    [Header("BotRelated")]
    public float shootRate = 3f;// shoots per seconds
    public float runToLocationDistance = 1f;
    [Header("Path Related")]
    public float distanceToHaveIntermediaryPath = 10f;
    [Header("UtilityLayer Related")]
    public int maxValueEnemyCount = 20;
    [Header("Experience Related")]
    public BotExperience botExp = BotExperience.Rookie;
    // make it be just one noise and be 3 diferrent BotData -> TODO revisar com joel, talvez seja mais facil ter so um e mudar por codigo na hora do treinamento
    [Header("Shooting Noise Related")]  
    public float rookieHitProb, interHitProb, advHitProb;
    public float[] rookieAimNoise, interAimNoise, advAimNoise;
    [Header("Decision Delay Noise Related")]
    public float rookieDecisionDelay, interDecisionDelay, advDecisionDelay;


    public float[] GetAimNoise(BotExperience targetExperience)
    {
        switch (targetExperience)
        {
            case BotExperience.Rookie:
                return rookieAimNoise;
                break;
            case BotExperience.Intermiediary:
                return interAimNoise;
                break;
            case BotExperience.Advanced:
                return advAimNoise;
                break;
            default:
                return null;
                break;
        }
    }

    public float GetHitProb(BotExperience targetExperience)
    {
        switch (targetExperience)
        {
            case BotExperience.Rookie:
                return rookieHitProb;
                break;
            case BotExperience.Intermiediary:
                return interHitProb;
                break;
            case BotExperience.Advanced:
                return advHitProb;
                break;
            default:
                return 0;
                break;
        }
    }

    public float GetDecisionDelay(BotExperience targetExperience)
    {
         
        switch (targetExperience)
        {
            case BotExperience.Rookie:
                return rookieDecisionDelay;
                break;
            case BotExperience.Intermiediary:
                return interDecisionDelay;
                break;
            case BotExperience.Advanced:
                return advDecisionDelay;
                break;
            default:
                return 0;
                break;
        }
    }

}
