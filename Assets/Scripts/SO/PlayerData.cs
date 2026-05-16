using UnityEngine;

[CreateAssetMenu(fileName = "PlayerData", menuName = "Scriptable Objects/PlayerData")]
public class PlayerData : ScriptableObject
{
    [Header("Other Related")]
    public int life = 3;
    public float damageCooldown = 1;
    [SerializeField] public RunSO rData;
    [Header("Movement Related")]
    public float speed = 100f;
    public float minSpeed = 5f;
    public float maxSpeed = 8f;
    [Header("FOV Related")]
    [SerializeField] public float baseStartingAngle = 0;
    [SerializeField] public float baseFov = 90f;
    [SerializeField] public float baseViewDistance = 5f;

    [SerializeField] public float aimAngle = 0;
    [SerializeField] public float aimFov = 45f;
    [SerializeField] public float aimViewDistance = 10f;

    //For now i will do basic Upgrade logic (direct stats), not item base logic for upgrades
    [Header("Bullet Related")]
    [SerializeField] public float bulletSpeed = 20f;
    [SerializeField] public int bulletDamage = 1;
    [SerializeField] public int bulletPierce = 1;
    [SerializeField] public int bulletQuantity = 1;
    [SerializeField] public GameObject bulletObj; // --> preencher no editor

    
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

    public void StartBullet(BulletController bulletController)
    {
        bulletController.GetStats(bulletDamage,bulletSpeed,bulletPierce);
    }

    public void AddSpeed()
    {
        maxSpeed += 1f;
    }

    public void AddHealth()
    {
        life += 1;
    }

    public void AddBulletPierce()
    {
        bulletPierce += 1;
    }

    public void AddAimViewDistance()
    {
        aimViewDistance += 1f;
    }

}
