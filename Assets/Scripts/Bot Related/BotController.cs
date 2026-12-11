using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEditor.Search;
using UnityEngine;
using UnityEngine.AI;

public class BotController : PlayerController, ILogable
{
    BotData botData;

    [SerializeField] private bool randomStartRunExp = true;
    [SerializeField] private BotData.BotExperience currentBotExp;


    //Runtime related
    public GameObject targetRelic;
    public GameObject targetPortal;
    public GameObject targetWithNoise;

    //Mov related
    [SerializeField] protected Transform targetMoveLocation;
    [SerializeField] protected NavMeshAgent agent;
    [SerializeField] protected float distanceToHaveInterGoal;
    [SerializeField] protected GameObject intermediaryGoal;

    //Utiliy layer
    [SerializeField] protected GameManager gameManager;
    [SerializeField] protected string gmName = "GameManager";

    //Shooter Related
    [SerializeField] protected BotRotateToTarget rotator;

    //State Related 
    [SerializeField] protected BotState lastBotState = BotState.Not_Started;
    [SerializeField] protected BotState currentBotState = BotState.Search;
    [SerializeField] protected bool stateInitated = false;

    //Fight Related
    [SerializeField] protected CloseEnemyCounter enemyCounter; // --> preenchido no editor
    [SerializeField] protected BotShooterController botShooter; // --> preenchido no editor
    protected GameObject lastEnemy = null;

    //Telemetry Variables

    protected int currentEnemyCount = 0;
    protected float distanceToRelic = -1f;
    protected float distanceToPortal = -1f;
    protected float distanceToClosestEnemy = -1f;
    protected double searchStateValue = 0;
    protected double flightStateValue = 0;
    protected double fightStateValue = 0;
    private bool episodeResetting;

    protected override void Awake()
    {
        base.Awake();
        

    }
    protected void Start()
    {
        botData = pData as BotData;
        SelectExperienceForNewRun();
        LogEpisodeExperience();
        botShooter = GetComponent<BotShooterController>();
        botShooter.botData = (BotData)this.pData;
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        distanceToHaveInterGoal = (this.pData as BotData).distanceToHaveIntermediaryPath;
        try
        {
            gameManager = GameObject.Find(gmName).GetComponent<GameManager>();
        }
        catch (System.Exception)
        {
            Debug.Log("Game Manager: " + gmName + "nao encontrato");
            throw;
        }

        if (gameManager.DeployTestMode)
        {
            SetExperienceForNewRun(gameManager.TargetTestDeploy);
        }

        //UpdateTarget();
        BotConfiguration();
        botShooter.OnReadyToShoot += ReadyToShoot;

        StartCoroutine(UtilityLayerWithDelay()); //REMEMBER TO KILL ALL COROUTINE WHEN RESETING THE SIMULATION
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
        if (episodeResetting) return;

        HandleDamageCooldown();

        //OLD
        //currentBotState = UtilityLayer();

        


        switch (currentBotState)
        {
            case BotState.Fight:
                FightState();
                lastBotState = BotState.Fight;
                break;
            case BotState.Flight:
                FlightState();
                lastBotState = BotState.Flight;
                break;
            case BotState.Search:
                SearchState();
                lastBotState = BotState.Search;
                break;
            default:
                break;
        }

        if (agent.pathPending)
        {
            //Debug.LogWarning("Calculating path " +Time.deltaTime);
        }

    }

    /// <summary>
    /// Responsable for calculating the value of the possible states of the bot
    /// </summary>
    /// <returns></returns>
    protected BotState UtilityLayer()
    {
        //This is the brain of the bot
        BotState nextState = UtililityLayerProcess();
        //if searchStateValue > fligyt there is no reason to calculate it again



        //Debug.LogWarning("Flight Value: "+flightStateValue+" Search Value: "+searchStateValue+ " Fight Value: "+fightStateValue+" Chosen State: "+nextState);
        //fightStateValue
        //searchStateValue 

        //If the next state is different than the previus state, set as not started
        if (lastBotState != nextState)
        {
            if (lastBotState == BotState.Fight)
            {
                botShooter.SetIsInFightMode(false);
            }

            stateInitated = false;
        }
        return nextState;
    }


    /// <summary>
    /// method Overload to be a void
    /// </summary>
    protected IEnumerator UtilityLayerWithDelay()
    {
        while (episodeResetting)
        {
            yield return null;
        }

        BotState nextState = UtililityLayerProcess();
        //if searchStateValue > fligyt there is no reason to calculate it again


        //Debug.LogWarning("Flight Value: "+flightStateValue+" Search Value: "+searchStateValue+ " Fight Value: "+fightStateValue+" Chosen State: "+nextState);
        //fightStateValue
        //searchStateValue 

        //If the next state is different than the previus state, set as not started

        yield return new WaitForSeconds(botData.GetDecisionDelay(currentBotExp));

        if (episodeResetting) yield break;

        if (lastBotState != nextState)
        {
            if (lastBotState == BotState.Fight)
            {
                botShooter.SetIsInFightMode(false);
            }

            stateInitated = false;
        }

        currentBotState = nextState;

        if (!episodeResetting)
        {
            StartCoroutine(UtilityLayerWithDelay());
        }
    }

    public void SetEpisodeResetting(bool resetting)
    {
        episodeResetting = resetting;

        if (resetting)
        {
            StopAllCoroutines();
            if (botShooter != null)
            {
                botShooter.SetIsInFightMode(false);
            }

            targetRelic = null;
            targetPortal = null;
            targetMoveLocation = null;
            if (rotator != null)
            {
                rotator.SetTargetToLookAt((Transform)null);
            }
        }
        else
        {
            StartCoroutine(UtilityLayerWithDelay());
        }

    }

    /// <summary>
    /// Selects the experience used for a new run, or restores the configured BotData experience.
    /// </summary>
    public void SelectExperienceForNewRun()
    {
        if (botData == null)
        {
            botData = pData as BotData;
        }

        if (botData == null)
        {
            Debug.LogWarning("Cannot select bot experience because BotData is missing.", this);
            return;
        }

        if (randomStartRunExp)
        {
            int experienceCount = Enum.GetValues(typeof(BotData.BotExperience)).Length;
            currentBotExp = (BotData.BotExperience)UnityEngine.Random.Range(0, experienceCount);
        }
        else
        {
            currentBotExp = botData.botExp;
        }

    }

    /// <summary>Sets a fixed experience profile for every run in a deploy test.</summary>
    public void SetExperienceForNewRun(BotData.BotExperience experience)
    {
        if (botData == null) botData = pData as BotData;
        if (botData == null)
        {
            Debug.LogWarning("Cannot set bot experience because BotData is missing.", this);
            return;
        }
        currentBotExp = experience;
    }

    public BotState CurrentBotState => currentBotState;

    public void LogEpisodeExperience()
    {
        Debug.Log($"New bot episode started with experience: {currentBotExp}.", this);
    }

    protected BotState UtililityLayerProcess()
    {
        //This is the brain of the bot
        byte hasRelicBinary = Unsafe.As<bool, byte>(ref hasRelic);

        BotState nextState = BotState.Search;
        distanceToRelic = Vector2.Distance((Vector2)this.transform.position, (Vector2)targetRelic.transform.position);

        distanceToPortal = Vector2.Distance((Vector2)this.transform.position, (Vector2)targetPortal.transform.position);

        searchStateValue = (1 - hasRelicBinary) * ((Math.Min((gameManager.TimeSinceStartOfRun / (60 * 10)), 1) * 2 + (1 / (distanceToRelic + 1))) / 3);

        flightStateValue = hasRelicBinary * ((Math.Min((gameManager.TimeSinceStartOfRun / (60 * 10)), 1) * 2 + (1 / (distanceToPortal + 1))) / 3);



        currentEnemyCount = enemyCounter.GetCloseEnemyCount();

        if (currentEnemyCount > 0)
        {
            var closestEnemy = enemyCounter.GetClosestEnemy();
            distanceToClosestEnemy = closestEnemy.distance;
            fightStateValue = ((2 * Math.Min(currentEnemyCount / (pData as BotData).maxValueEnemyCount, 1) + (1 / (closestEnemy.distance + 1))) / 3);
        }
        else
        {
            // n�o temos nenhum inimigo perto
            // quando n�o temos inimigo esse calculo se aproxima de infinito , perguntar pro sor se posso deixar assim
            distanceToClosestEnemy = -1f;
            fightStateValue = 0;
        }

        if (fightStateValue >= searchStateValue && fightStateValue >= flightStateValue)
        {
            nextState = BotState.Fight;
        }
        else if (flightStateValue >= searchStateValue)
        {
            nextState = BotState.Flight;
        }

        return nextState;
    }



    protected void SearchState()
    {
        //if we need to make initialization
        if (!stateInitated && lastBotState != BotState.Search)
        {   
            //If the goal is too far away make a intermediary goal, else just set goal
            if (Vector2.Distance((Vector2)this.transform.position, (Vector2)targetRelic.transform.position) > distanceToHaveInterGoal)
            {
                LiveUpdateIntermediaryGoal(targetRelic.transform);

                
            }
            else 
            {
                UpdateTarget();
            }
            

            //Demonstra��o
            UpdateTarget();

            stateInitated = true;
            
        }


        
        //If the real target is closer then the intermediary goal, set it as goal
        if (Vector2.Distance((Vector2)this.transform.position, (Vector2)targetRelic.transform.position) <= distanceToHaveInterGoal)
        {
            UpdateTarget();
        }
        else 
        {
            //Debug.Log("UpdateIntermediary");
            LiveUpdateIntermediaryGoal(targetRelic.transform);
        }


        /*
        //OLD CODE WHEN DIDN'T HAD UTILITY LAYER

        //for now i am going to just change state when more or equal then 5 enemies close
        if (enemyCounter.GetCloseEnemyCount() >= 5)
        {
            stateInitated = false;
            lastBotState = BotState.Search;
            currentBotState = BotState.Fight;
        }

        if (hasRelic)
        {
            stateInitated = false;
            lastBotState = BotState.Search;
            currentBotState = BotState.Flight;
        }
        */

    }



    protected void FightState()
    {
        //if we need to make initialization
        if (!stateInitated && lastBotState != BotState.Fight)
        {
            botShooter.SetIsInFightMode(true);

        }
        var closestEnemy = enemyCounter.GetClosestEnemy();



        //Now that there is delay in beetwhen states, there are siotuations that we dont have closest enemy
        if (closestEnemy.gameObject != null)
        {
            Vector3 runToPosition = CalcRunToLocation(closestEnemy.gameObject.transform, (this.pData as BotData).runToLocationDistance);
            agent.SetDestination(runToPosition);
        }


        /*
        //OLD CODE WHEN DIDN'T HAD UTILITY LAYER

        //for now i am going to just change state when less then 5 enemies close
        if (enemyCounter.GetCloseEnemyCount() < 5)
        {
            stateInitated = false;
            botShooter.SetIsInFightMode(false);
            lastBotState = BotState.Fight;
            if (hasRelic)
            {
                currentBotState = BotState.Flight;
            }
            else 
            {
                currentBotState = BotState.Search;
            }
                
        }
        */
    }

    protected void ReadyToShoot()
    {
        var closestEnemy = enemyCounter.GetClosestEnemy();

        //Now that there is delay in beetwhen states, there are siotuations that we dont have closest enemy
        if (closestEnemy.gameObject != null)
        { 

            //Check wich bot of the current bots around me are the closest
            float probHit = UnityEngine.Random.Range(0, 101);
            Vector3 targetVector;
            if (probHit <= botData.GetHitProb(currentBotExp))
            {
                //hit
               //Debug.Log("HIT -> ProHit: " + probHit + " cut:" + botData.GetHitProb(currentBotExp));
               targetVector = closestEnemy.gameObject.transform.position;


            }
            else
            {
                //dont hit
                //Debug.Log("MISS -> ProHit: " + probHit + " cut:" + botData.GetHitProb(currentBotExp));

                float[] noiseRange = botData.GetAimNoise(currentBotExp);

                float noiseX, noiseY;
                GenerateNoise(noiseRange, out noiseX, out noiseY);

                targetVector = closestEnemy.gameObject.transform.position;

                targetVector = new Vector3(targetVector.x + noiseX, targetVector.y + noiseY, targetVector.z);


            }




            //new Transform targetTransform = 
            rotator.SetTargetToLookAt(targetVector);

        }
    }

    protected static void GenerateNoise(float[] noiseRange, out float noiseX, out float noiseY)
    {
        //X positive or negative?
        if (UnityEngine.Random.Range(0, 2) < 1)
        {
            noiseX = UnityEngine.Random.Range(noiseRange[0], noiseRange[1]);
            //Y positive or negative?
            if (UnityEngine.Random.Range(0, 2) < 1)
            {
                noiseY = UnityEngine.Random.Range(noiseRange[0], noiseRange[1]);
            }
            else
            {
                noiseY = -(UnityEngine.Random.Range(noiseRange[0], noiseRange[1]));
            }
        }
        else
        {   //Y positive or negative?

            noiseX = -(UnityEngine.Random.Range(noiseRange[0], noiseRange[1]));

            if (UnityEngine.Random.Range(0, 2) < 1)
            {
                noiseY = UnityEngine.Random.Range(noiseRange[0], noiseRange[1]);
            }
            else
            {
                noiseY = -(UnityEngine.Random.Range(noiseRange[0], noiseRange[1]));
            }
        }
    }

    protected void FlightState()
    {
        //if we need to make initialization
        if (!stateInitated && lastBotState != BotState.Flight)
        {
            
            //If the goal is too far away make a intermediary goal, else just set goal
            if (Vector2.Distance((Vector2)this.transform.position, (Vector2)targetPortal.transform.position) > distanceToHaveInterGoal)
            {
                LiveUpdateIntermediaryGoal(targetPortal.transform);
            }
            else
            {
                UpdateTarget();
            }
            
            UpdateTarget();

            stateInitated = true;

        }

        
        //If the real target is closer then the intermediary goal, set it as goal
        if (Vector2.Distance((Vector2)this.transform.position, (Vector2)targetPortal.transform.position) <= distanceToHaveInterGoal)
        {
            UpdateTarget();
        }
        else
        {
            LiveUpdateIntermediaryGoal(targetPortal.transform);
        }


                /*
        //OLD CODE WHEN DIDN'T HAD UTILITY LAYER

        //for now i am going to just change state when more or equal then 5 enemies close
        if (enemyCounter.GetCloseEnemyCount() >= 5)
        {
            stateInitated = false;
            lastBotState = BotState.Flight;
            currentBotState = BotState.Fight;
        }

        if (!hasRelic)
        {
            stateInitated = false;
            lastBotState = BotState.Flight;
            currentBotState = BotState.Search;
        }
                */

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

    public override void ResetForEpisode(Vector3 spawnPosition)
    {
        StopAllCoroutines();
        base.ResetForEpisode(spawnPosition);

        currentBotState = BotState.Search;
        lastBotState = BotState.Not_Started;
        stateInitated = false;
        currentEnemyCount = 0;
        distanceToClosestEnemy = -1f;
        hasRelic = false;

        if (botShooter != null)
        {
            botShooter.ResetForEpisode();
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.Warp(spawnPosition);
        }

        if (targetRelic != null && targetPortal != null)
        {
            UpdateTarget();
        }

    }

    public void SetTarget(Transform currentTarget)
    {
        targetMoveLocation = currentTarget;
        rotator.SetTargetToLookAt(targetMoveLocation);
        agent.SetDestination(targetMoveLocation.position);

    }

    protected void UpdateTarget()
    {
        targetMoveLocation = UpdateTargetLocationWithRelic();
        rotator.SetTargetToLookAt(targetMoveLocation);
        agent.SetDestination(targetMoveLocation.position);
    }

    protected void LiveUpdateIntermediaryGoal(Transform targetLocation)
    {
        Vector2 intermediaryGoalPosition = CalcIntermediaryGoalLocation(targetLocation, distanceToHaveInterGoal);
        //TODO na verdade � aqui que eu tenho que colocar o noise

        float probHit = UnityEngine.Random.Range(0, 101);
        if (botData.useIntermediaryGoalNoise)
        {
            if (probHit <= botData.GetRightPathProb(currentBotExp))
            {
                //hit
                //Debug.Log("HIT -> ProHit: " + probHit + " cut:" + botData.GetHitProb(currentBotExp));
                intermediaryGoal.transform.position = new Vector3(intermediaryGoalPosition.x, intermediaryGoalPosition.y, this.transform.position.z);


            }
            else
            {
                //dont hit -> add noise
                //Debug.Log("MISS -> ProHit: " + probHit + " cut:" + botData.GetHitProb(currentBotExp));

                float[] noiseRange = botData.GetPathNoise(currentBotExp);

                float noiseX, noiseY;
                GenerateNoise(noiseRange, out noiseX, out noiseY);

                intermediaryGoal.transform.position = new Vector3(intermediaryGoalPosition.x + noiseX, intermediaryGoalPosition.y + noiseY, this.transform.position.z);

            }

        }
        else 
        {
            intermediaryGoal.transform.position = new Vector3(intermediaryGoalPosition.x, intermediaryGoalPosition.y, this.transform.position.z);
        }


            SetTarget(intermediaryGoal.transform);
    }

    protected void BotConfiguration()
    {
        //throw new NotImplementedException();
    }

    protected Transform UpdateTargetLocationWithRelic()
    {


        if (!hasRelic)
        {
            return targetRelic.transform;

        }
        else
        {
            return targetPortal.transform;
        }
    }

    protected Transform UpdateTargetLocationWithRelicWithNoise()
    {
        //NotUsed

        //Seria aqui o sorteio de posi��o em volta do objetivo
        //Check wich bot of the current bots around me are the closest
        float probHit = UnityEngine.Random.Range(0, 101);
        Vector3 targetVector;
        if (probHit <= botData.GetRightPathProb(currentBotExp))
        {
            //hit
            //Debug.Log("HIT -> ProHit: " + probHit + " cut:" + botData.GetHitProb(currentBotExp));
            

            if (!hasRelic)
            {
                return targetRelic.transform;

            }
            else
            {
                return targetPortal.transform;
            }
        }
        else
        {
            //dont hit
            //Debug.Log("MISS -> ProHit: " + probHit + " cut:" + botData.GetHitProb(currentBotExp));

            float[] noiseRange = botData.GetPathNoise(currentBotExp);

            float noiseX, noiseY;
            GenerateNoise(noiseRange, out noiseX, out noiseY);


            if (!hasRelic)
            {
                targetVector =  targetRelic.transform.position;

            }
            else
            {
                targetVector = targetRelic.transform.position;
            }

            targetVector = new Vector3(targetVector.x + noiseX, targetVector.y + noiseY, targetVector.z);
            targetWithNoise.transform.position = targetVector;
            return targetWithNoise.transform;

        }

    }

    protected override void TakeRelic()
    {
        base.TakeRelic();
        UpdateTarget();
    }

    //Ai made it
    protected Vector3 CalcRunToLocation(Transform closestEnemy,float distanceToGetBack)
    {
        Vector2 runDirection = (this.transform.position - closestEnemy.position).normalized;

        Vector2 inter = (Vector2)this.transform.position + (runDirection * distanceToGetBack);

        return new Vector3(inter.x, inter.y, this.transform.position.z);
    }

    protected Vector3 CalcIntermediaryGoalLocation(Transform targetLocation, float distanceToGoTo)
    {
        Vector2 runDirection = (targetLocation.position - this.transform.position).normalized;

        //Debug.Log(runDirection);
        Vector2 inter = (Vector2)this.transform.position + (runDirection * distanceToGoTo);

        return new Vector3(inter.x, inter.y, this.transform.position.z);
    }

    public IReadOnlyDictionary<string, object> GetLoggableVariables()
    {
        return new Dictionary<string, object>
        {
            ["currentBotState"] = currentBotState,
            ["life"] = currentLife,
            ["distanceToClosestEnemy"] = distanceToClosestEnemy,
            ["currentEnemyCount"] = currentEnemyCount,
            ["hasRelic"] = hasRelic,
            ["distanceToPortal"] = distanceToPortal,
            ["distanceToRelic"] = distanceToRelic,
            ["searchStateValue"] = searchStateValue,
            ["flightStateValue"] = flightStateValue,
            ["fightStateValue"] = fightStateValue
        };
    }
    public enum BotState 
    { 
        Fight,Flight,Search,Not_Started
    }


    protected void OnDisable()
    {
        //Kill all co routines
        StopAllCoroutines();
    }

}





