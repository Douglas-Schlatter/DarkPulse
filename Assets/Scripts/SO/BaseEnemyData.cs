using UnityEngine;

[CreateAssetMenu(fileName = "BaseEnemyData", menuName = "Scriptable Objects/BaseEnemyData")]
public class BaseEnemyData : ScriptableObject
{
    public int life = 1;
    public float speed = 3.5f;
    public float maxDistanceUntilSuicide = 80f;
}
