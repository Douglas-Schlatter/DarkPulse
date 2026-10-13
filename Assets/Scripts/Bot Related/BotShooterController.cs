using System;
using UnityEditor.Search;
using UnityEngine;

public class BotShooterController : ShooterController
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] protected bool isInFightMode = false;
    [SerializeField] public  BotData botData;

    //ShootRate Related
    //[SerializeField] protected bool canShoot = true;
    [SerializeField] protected float currentShootRate = 3f;
    [SerializeField] protected float nextShotTime;

    public event Action OnReadyToShoot;
    protected override void Start()
    {
        base.Start();
        currentShootRate = botData.shootRate;
        nextShotTime = Time.time + 1f / currentShootRate;
    }

    // Update is called once per frame
    protected override void Update()
    {
        if (Time.time >= nextShotTime && isInFightMode)
        {
            OnReadyToShoot?.Invoke();

            Shoot();
            nextShotTime = Time.time + 1f / currentShootRate;
        }
    }



    public void SetIsInFightMode(bool targetBool)
    {
        isInFightMode = targetBool;
        //reset 
    }

    public void ResetForEpisode()
    {
        isInFightMode = false;
        aiming = false;
        if (pData != null && fovScript != null)
        {
            pData.UpdateAimDownSights(fovScript, false);
        }

        nextShotTime = Time.time + 1f / Mathf.Max(currentShootRate, 0.01f);
    }



}
