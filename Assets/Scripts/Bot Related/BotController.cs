using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor.Search;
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

    //Shooter Related
    [SerializeField] protected RotateToTarget rotator;

    //State Related 
    [SerializeField] protected BotState lastBotState = BotState.Not_Started;
    [SerializeField] protected BotState currentBotState = BotState.Search;
    [SerializeField] protected bool stateInitated = false;

    //Fight Related
    [SerializeField] protected CloseEnemyCounter enemyCounter; // --> preenchido no editor
    [SerializeField] protected BotShooterController botShooter; // --> preenchido no editor
    protected override void Awake()
    {
        base.Awake();
        

    }
    protected void Start()
    {
        botShooter = GetComponent<BotShooterController>();
        botShooter.botData = (BotData)this.pData;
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
        agent.acceleration = pData.speed;
    }

    override protected void Update()
    {
        HandleDamageCooldown();
        switch (currentBotState)
        {
            case BotState.Fight:
                FightState();
                break;
            case BotState.Flight:
                FlightState();
                break;
            case BotState.Search:
                SearchState();
                break;
            default:
                break;
        }

        if (agent.pathPending)
        {
            Debug.LogWarning("Calculating path " +Time.deltaTime);
        }

    }

    protected void SearchState()
    {
        //if we need to make initialization
        if (!stateInitated && lastBotState != BotState.Search)
        {
            UpdateTarget();
            stateInitated = true;
            
        }
        //for now i am going to just change state when more or equal then 5 enemies close
        if (enemyCounter.GetCloseEnemyCount() >= 5)
        {
            stateInitated = false;
            lastBotState = BotState.Search;
            currentBotState = BotState.Fight;
        }
        

    }
    protected void FightState()
    {
        //if we need to make initialization
        if (!stateInitated && lastBotState != BotState.Fight)
        {
            //UpdateTarget();
            var closestEnemy = enemyCounter.GetClosestEnemy();
            rotator.SetTargetToLookAt(closestEnemy.gameObject.transform);
            botShooter.SetIsInFightMode(true);
            Vector3 runToPosition = CalcRunToLocation(closestEnemy.gameObject.transform, (this.pData as BotData).runToLocationDistance);
            agent.SetDestination(runToPosition);
        }
        //Check wich bot of the current bots around me are the closest


        //for now i am going to just change state when less then 5 enemies close
        if (enemyCounter.GetCloseEnemyCount() < 5)
        {
            stateInitated = false;
            botShooter.SetIsInFightMode(false);
            lastBotState = BotState.Fight;
            currentBotState = BotState.Search;
        }
    }


    protected void FlightState()
    {
        throw new NotImplementedException();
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
        rotator.SetTargetToLookAt(targetMoveLocation);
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
        rotator.SetTargetToLookAt(targetMoveLocation);
        agent.SetDestination(targetMoveLocation.position);
    }

    protected override void TakeRelic()
    {
        base.TakeRelic();
        UpdateTarget();
    }

    protected Vector3 CalcRunToLocation(Transform closestEnemy,float distanceToGetBack)
    {
        Vector2 runDirection = (this.transform.position - closestEnemy.position).normalized;

        Vector2 inter = (Vector2)this.transform.position + (runDirection * distanceToGetBack);

        return new Vector3(inter.x, inter.y, this.transform.position.z);
    }

    public enum BotState 
    { 
        Fight,Flight,Search,Not_Started
    }




}
