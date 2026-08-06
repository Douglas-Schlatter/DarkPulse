using UnityEngine;
using UnityEngine.AI;

public class BotController : PlayerController
{
    //Runtime related
    public GameObject targetRelic;
    public GameObject targetPortal;

    //Mov related
    [SerializeField] protected Transform targetMoveLocation;
    [SerializeField] protected NavMeshAgent agent;
    protected override void Awake()
    {
        base.Awake();
        

    }
    protected void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;

        //UpdateTarget();
    }

    protected void OnEnable()
    {

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        //agent.speed = enemyData.speed; 
        agent.speed = pData.maxSpeed;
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
        UpdateTarget();
    }

    public void SetTarget(Transform currentTarget)
    {
        targetMoveLocation = currentTarget;
        agent.SetDestination(targetMoveLocation.position);
    }

    protected void UpdateTarget()
    {
        if (!hasRelic)
        {
            targetMoveLocation = targetRelic.transform;
        }
        else
        {
            targetMoveLocation = targetPortal.transform;
        }
        agent.SetDestination(targetMoveLocation.position);
    }

    protected override void TakeRelic()
    {
        base.TakeRelic();
        UpdateTarget();
    }
}
