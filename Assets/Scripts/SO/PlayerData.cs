using UnityEngine;

[CreateAssetMenu(fileName = "PlayerData", menuName = "Scriptable Objects/PlayerData")]
public class PlayerData : ScriptableObject
{
    [Header("Movement Related")]
    public float speed = 100f;
    public float minSpeed = 5f;
    public float maxSpeed = 25f;
    [Header("FOV Related")]
    [SerializeField] public float baseStartingAngle = 0;
    [SerializeField] public float baseFov = 90f;
    [SerializeField] public float baseViewDistance = 5f;

    [SerializeField] public float aimAngle = 0;
    [SerializeField] public float aimFov = 45f;
    [SerializeField] public float aimViewDistance = 10f;


    //FOV Related
    public void SetFov(FieldOfView targetFOVScript)
    {
        targetFOVScript.PDataSets(baseStartingAngle, baseFov, baseViewDistance);
    }

    public void UpdateAimDownSights(FieldOfView targetFOVScript,bool aiming)
    {
       
        
        if (aiming)
        {
            targetFOVScript.SetFov(aimFov);
            targetFOVScript.SetViewDistance(aimViewDistance);
        }
        else
        {
            targetFOVScript.SetFov(baseFov);
            targetFOVScript.SetViewDistance(baseViewDistance);
        }
    }


}
