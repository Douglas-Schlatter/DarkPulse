using System;
using System.Collections.Generic;
using System.Collections;
using System.Xml.Linq;
using UnityEngine;
public class GameManager : MonoBehaviour, ILogable
{

    [SerializeField]protected PlayerController instancePlayer; // depois tem que fazer a mesma estrutura de
                                                         // de get com o player que vai ser um bot -> get by name in scene  _> pbot1 pbot2 ..

    [SerializeField] protected int currentRelics = 0;
    [SerializeField] protected int finalScore;

    [SerializeField] PlayerData BasePlayerData;

    //Relic related
    protected MapGenerator mapGenerator;
    public List<GameObject> possiblePositions;
    public GameObject relicPrefab;
    public GameObject targetRelic;
    public GameObject homePortal;
    public GameObject playerRelicHolder; //mdar como isso esta sendo feito dps
    public SimpleRotateToTarget playerFollowRelic;

    //Time Related
    public double TimeSinceStartOfRun = 0d;
    [Header("Deploy Test")]
    public bool DeployTestMode = false;
    [Min(1)] public int NumberOfTests = 100;
    public BotData.BotExperience TargetTestDeploy = BotData.BotExperience.Rookie;
    public int SimulationID = 0;

    private Vector3 playerSpawnPosition;
    private bool resetInProgress;
    private double simulationTime;
    private bool deployTestFinished;
    private bool startNextDeploySimulation;

    public double DeploySimulationTime => simulationTime;
    public bool IsDeployTestResetting => resetInProgress;

    protected void Awake()
    {
        playerSpawnPosition = instancePlayer.transform.position;
        SubscribePlayerEvents();
    }

    void Start()
    {
        mapGenerator = GameObject.Find("MapGenerator").GetComponent<MapGenerator>();
        targetRelic = mapGenerator.GetCurrentRelic();
        //SpawnRandomRelic();
        SetRelic();

        if (DeployTestMode)
        {
            SimulationID = 0;
            FindObjectOfType<GameInstanceLogger>()?.BeginDeploySimulation(SimulationID);
        }

        if (instancePlayer is BotController botInstance)
        {
            botInstance.SetRuntimeVars(targetRelic, homePortal);
            //If there hasnt  any runData, create one
            if (botInstance.pData.rData == null)
            {
                RunSO target = ScriptableObject.CreateInstance<RunSO>();
                botInstance.pData.rData = target;
            }
            Debug.Log("RunSo Data: \n Life:"+ botInstance.pData.rData.bonusHealth +"\n bPierce: "
                + botInstance.pData.rData.bonusPierce + "\n bSpeed: "+ botInstance.pData.rData.bonusSpeed+ "\n bVision: "+ botInstance.pData.rData.bonusVision);
        }

    }

    // Update is called once per frame
    void Update()
    {
        if (!DeployTestMode || deployTestFinished) return;

        if (!resetInProgress)
        {
            simulationTime += Time.deltaTime;
        }
    }

    private void FixedUpdate()
    {
        if (resetInProgress) return;

        TimeSinceStartOfRun += Time.deltaTime;
        //Arredondando por causa de erro numerico
        TimeSinceStartOfRun = Math.Round(TimeSinceStartOfRun, 2);
        //Debug.Log(TimeSinceStartOfRun);
    }

    public IReadOnlyDictionary<string, object> GetLoggableVariables()
    {
        return new Dictionary<string, object>
        {
            ["TimeSinceStartOfRun"] = TimeSinceStartOfRun
        };
    }

    public Transform GetPlayerTransform()
    {
        return instancePlayer.transform;
    }

    protected void LostGame()
    {
        if (resetInProgress) return;

        Debug.Log("PlayerBot lost the run.", instancePlayer);
        Debug.Log("Perdeu Jogo");
        if (DeployTestMode && !deployTestFinished)
        {
            FindObjectOfType<GameInstanceLogger>()?.RecordDeployDeath(SimulationID);
            SimulationID++;
            if (SimulationID >= Mathf.Max(1, NumberOfTests))
            {
                FinishDeployLog();
                return;
            }
            simulationTime = 0d;
            startNextDeploySimulation = true;
        }
        BotShooterController botShooter = instancePlayer.GetComponent<BotShooterController>();
        if (botShooter != null)
        {
            botShooter.ResetAccuracy();
        }

        FindObjectOfType<GameInstance>()?.ResetRunTelemetryAfterLoss();
        AIDirectorAgent directorAgent = FindObjectOfType<AIDirectorAgent>();
        if (directorAgent != null)
        {
            directorAgent.EndEpisode();
        }

        ResetPlayerData();
        if (instancePlayer is BotController botPlayer)
        {
            if (DeployTestMode) botPlayer.SetExperienceForNewRun(TargetTestDeploy);
            else botPlayer.SelectExperienceForNewRun();
        }

        TimeSinceStartOfRun = 0d;
        StartCoroutine(ResetEpisode(botWon: false));
    }

    protected void WinGame()
    {
        if (resetInProgress) return;

        Debug.Log("PlayerBot won the run.", instancePlayer);
        Debug.Log("Ganhou Jogo");
        WeightedRandomUpgradeBot();
        GameInstance gameInstance = FindObjectOfType<GameInstance>();
        if (gameInstance != null)
        {
            gameInstance.RecordRelicDelivered();
            gameInstance.ResetDamageTelemetryForNewRun();
        }

        TimeSinceStartOfRun = 0d;
        StartCoroutine(ResetEpisode(botWon: instancePlayer is BotController));

    }

    private IEnumerator ResetEpisode(bool botWon)
    {
        resetInProgress = true;

        BotController botController = instancePlayer as BotController;
        if (botController != null)
        {
            botController.SetEpisodeResetting(true);
        }

        SpawnManager spawnManager = FindObjectOfType<SpawnManager>();
        if (spawnManager != null)
        {
            spawnManager.PrepareForEpisodeReset(preserveRunProgress: botWon, resetEnemyDataToBase: instancePlayer is BotController && !botWon);
        }

        if (!botWon)
        {
            FindObjectOfType<AIDirectorAgent>()?.RandomizeInitialValues();
        }

        if (instancePlayer != null)
        {
            instancePlayer.ResetForEpisode(playerSpawnPosition);
        }

        BulletController[] activeBullets = FindObjectsOfType<BulletController>();
        foreach (BulletController bullet in activeBullets)
        {
            bullet.Cancel();
        }

        currentRelics = 0;
        finalScore = 0;
        targetRelic = null;

        if (mapGenerator == null)
        {
            mapGenerator = GameObject.Find("MapGenerator").GetComponent<MapGenerator>();
        }

        yield return StartCoroutine(mapGenerator.RegenerateMap());

        targetRelic = mapGenerator.GetCurrentRelic();
        SetRelic();

        if (instancePlayer is BotController botInstance)
        {
            if (botInstance.pData.rData == null)
            {
                botInstance.pData.rData = ScriptableObject.CreateInstance<RunSO>();
            }

        }

        if (spawnManager != null)
        {
            spawnManager.StartEpisodeAfterMapReset();
        }

        if (instancePlayer != null)
        {
            if (instancePlayer is BotController botPlayer)
            {
                botPlayer.SetRuntimeVars(targetRelic, homePortal);
            }

            instancePlayer.ResetForEpisode(playerSpawnPosition);
        }

        SubscribePlayerEvents();
        if (botController != null)
        {
            if (!botWon)
            {
                botController.LogEpisodeExperience();
            }
            if (DeployTestMode) botController.SetExperienceForNewRun(TargetTestDeploy);
            botController.SetEpisodeResetting(false);
        }

        if (DeployTestMode && !deployTestFinished && startNextDeploySimulation)
        {
            FindObjectOfType<GameInstanceLogger>()?.BeginDeploySimulation(SimulationID);
            startNextDeploySimulation = false;
        }

        resetInProgress = false;
    }

    private void SubscribePlayerEvents()
    {
        if (instancePlayer == null) return;

        instancePlayer.OnPlayerDeath -= LostGame;
        instancePlayer.OnTakeRelic -= ChangePointer;
        instancePlayer.OnDeliverRelic -= WinGame;

        instancePlayer.OnPlayerDeath += LostGame;
        instancePlayer.OnTakeRelic += ChangePointer;
        instancePlayer.OnDeliverRelic += WinGame;
    }

    protected void WeightedRandomUpgradeBot()
    {
        BotController botController = instancePlayer as BotController;
        if (botController == null || botController.pData == null)
        {
            Debug.LogWarning("A bot with player data is required to apply an upgrade.");
            return;
        }

        PlayerData playerData = botController.pData;
        if (playerData.rData == null)
        {
           Debug.LogError("Missing RunDAta");
        }

        RunSO runData = playerData.rData;
        int maximumBonus = Math.Max(
            Math.Max(runData.bonusHealth, runData.bonusVision),
            Math.Max(runData.bonusSpeed, runData.bonusPierce));

        // Higher existing bonus counts produce lower selection weights.
        int lifeWeight = maximumBonus + 1 - runData.bonusHealth;
        int visionWeight = maximumBonus + 1 - runData.bonusVision;
        int maxSpeedWeight = maximumBonus + 1 - runData.bonusSpeed;
        int penetrationWeight = maximumBonus + 1 - runData.bonusPierce;
        int totalWeight = lifeWeight + visionWeight + maxSpeedWeight + penetrationWeight;

        int selectedWeight = UnityEngine.Random.Range(0, totalWeight+1);//not inclusive

        if (selectedWeight < lifeWeight)
        {
            Debug.Log("Choose Life");
            playerData.AddHealth();
            runData.bonusHealth++;
        }
        else if (selectedWeight < lifeWeight + visionWeight)
        {
            Debug.Log("Choose ViewDistance");
            playerData.AddAimViewDistance();
            runData.bonusVision++;
        }
        else if (selectedWeight < lifeWeight + visionWeight + maxSpeedWeight)
        {
            Debug.Log("Choose Speed");
            playerData.AddSpeed();
            runData.bonusSpeed++;
        }
        else
        {
            Debug.Log("Choose Pierce");
            playerData.AddBulletPierce();
            runData.bonusPierce++;
        }
    }
    public void SpawnRandomRelic()
    {
        if (possiblePositions == null || possiblePositions.Count == 0 || relicPrefab == null)
        {
            Debug.LogWarning("Assign valid relic positions and a relic prefab in the Inspector.");
            return;
        }

        int index = UnityEngine.Random.Range(0, possiblePositions.Count);
        GameObject chosenPosition = possiblePositions[index];

        targetRelic = Instantiate(relicPrefab, chosenPosition.transform.position, chosenPosition.transform.rotation);
        SetRelic();
    }

    private void SetRelic()
    {
        if (targetRelic == null)
        {
            return;
        }

        if (playerFollowRelic != null)
        {
            playerFollowRelic.target = targetRelic.transform;
        }

        FollowTarget followTarget = targetRelic.GetComponent<FollowTarget>();
        if (followTarget != null && playerRelicHolder != null)
        {
            followTarget.target = playerRelicHolder.transform;
        }
    }

    public void ChangePointer()
    {
        playerFollowRelic.target = homePortal.transform;
    }

    public void ResetPlayerData()
    {
        var playerController = instancePlayer.GetComponent<PlayerController>();
        if (playerController == null)
        {
            Debug.LogWarning("PlayerController was not found on instancePlayer.");
            return;
        }

        playerController.pData.life = BasePlayerData.life;
        playerController.pData.damageCooldown = BasePlayerData.damageCooldown;
        playerController.pData.rData = BasePlayerData.rData;
        playerController.pData.speed = BasePlayerData.speed;
        playerController.pData.minSpeed = BasePlayerData.minSpeed;
        playerController.pData.maxSpeed = BasePlayerData.maxSpeed;
        playerController.pData.baseStartingAngle = BasePlayerData.baseStartingAngle;
        playerController.pData.baseFov = BasePlayerData.baseFov;
        playerController.pData.baseViewDistance = BasePlayerData.baseViewDistance;
        playerController.pData.aimAngle = BasePlayerData.aimAngle;
        playerController.pData.aimFov = BasePlayerData.aimFov;
        playerController.pData.aimViewDistance = BasePlayerData.aimViewDistance;
        playerController.pData.bulletSpeed = BasePlayerData.bulletSpeed;
        playerController.pData.bulletDamage = BasePlayerData.bulletDamage;
        playerController.pData.bulletPierce = BasePlayerData.bulletPierce;
        playerController.pData.bulletQuantity = BasePlayerData.bulletQuantity;
        playerController.pData.bulletObj = BasePlayerData.bulletObj;
        playerController.pData.rData = null; // resets run data
    }

    protected void OnApplicationQuit()
    {
        FindObjectOfType<GameInstance>()?.FinishSimulation();
    }

    private void FinishDeployLog()
    {
        deployTestFinished = true;
        FindObjectOfType<GameInstanceLogger>()?.FinishDeployLog();
    }
}





