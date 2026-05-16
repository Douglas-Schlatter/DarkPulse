using UnityEngine;

[CreateAssetMenu(fileName = "RunSO", menuName = "Scriptable Objects/RunSO")]
public class RunSO : ScriptableObject
{
    public int currentScore = 0;
    public int oldScore = 0;
    public int bonusSpeed = 0;
    public int bonusHealth = 0;
    public int bonusPierce = 0;
    public int bonusVision = 0;
}
