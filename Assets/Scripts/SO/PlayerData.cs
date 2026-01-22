using UnityEngine;

[CreateAssetMenu(fileName = "PlayerData", menuName = "Scriptable Objects/PlayerData")]
public class PlayerData : ScriptableObject
{
    public float speed = 100f;
    public float minSpeed = 5f;
    public float maxSpeed = 25f;
}
