using System;
using System.Collections.Generic;
using UnityEditor.Search;
using UnityEngine;

public class BotShooterController : ShooterController, ILogable
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] protected bool isInFightMode = false;
    [SerializeField] public  BotData botData;

    //ShootRate Related
    //[SerializeField] protected bool canShoot = true;
    [SerializeField] protected float currentShootRate = 3f;
    [SerializeField] protected float nextShotTime;
    private int shotsFired;
    private int shotsHit;
    public float currentBotAccuracy { get; private set; }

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

    public void RecordShotFired()
    {
        shotsFired++;
        UpdateAccuracy();
    }

    public void ReceiveHitInfo(bool success)
    {
        if (success)
        {
            shotsHit++;
        }

        UpdateAccuracy();
    }

    public void ResetAccuracy()
    {
        shotsFired = 0;
        shotsHit = 0;
        currentBotAccuracy = 0f;
    }

    private void UpdateAccuracy()
    {
        if (shotsFired == 0)
        {
            currentBotAccuracy = 0f;
            return;
        }

        currentBotAccuracy = (float)shotsHit / shotsFired;
    }

    public IReadOnlyDictionary<string, object> GetLoggableVariables()
    {
        return new Dictionary<string, object>
        {
            ["currentBotAccuracy"] = currentBotAccuracy
        };
    }



}
