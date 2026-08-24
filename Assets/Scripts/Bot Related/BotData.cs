using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "BotData", menuName = "Scriptable Objects/BotData")]
public class BotData : PlayerData
{
    [Header("BotRelated")]
    public float shootRate = 3f;// shoots per seconds
    public float runToLocationDistance = 1f;
    [Header("Path Related")]
    public float distanceToHaveIntermediaryPath = 10f;
    [Header("UtilityLayer Related")]
    public int maxValueEnemyCount = 20;

}
