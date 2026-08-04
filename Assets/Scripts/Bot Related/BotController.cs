using UnityEngine;

public class BotController : PlayerController
{
    public GameObject targetRelic;
    public GameObject targetPortal;
    protected override void Awake()
    {
        base.Awake();

    }
    override protected void Update()
    {
        HandleDamageCooldown();
    }

    override protected void LateUpdate()
    {
        
    }

    public void SetRuntimeVars(GameObject targetRelic,GameObject targetPortal)
    {
        this.targetPortal = targetPortal;
        this.targetRelic = targetRelic;
    }
}
