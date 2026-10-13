using System;
using System.Collections.Generic;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    public double timeSinceStartSim = 0f;

    protected void Awake()
    {
        instancePlayer.OnPlayerDeath += LostGame;
        instancePlayer.OnTakeRelic += ChangePointer;
        instancePlayer.OnDeliverRelic += WinGame;
    }

    void Start()
    {
        mapGenerator = GameObject.Find("MapGenerator").GetComponent<MapGenerator>();
        targetRelic = mapGenerator.GetCurrentRelic();
        //SpawnRandomRelic();
        SetRelic();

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
        
    }

    private void FixedUpdate()
    {
        timeSinceStartSim += Time.deltaTime;
        //Arredondando por causa de erro numerico
        timeSinceStartSim = Math.Round(timeSinceStartSim, 2);
        //Debug.Log(timeSinceStartSim);
    }

    public IReadOnlyDictionary<string, object> GetLoggableVariables()
    {
        return new Dictionary<string, object>
        {
            ["timeSinceStartSim"] = timeSinceStartSim
        };
    }

    public Transform GetPlayerTransform()
    {
        return instancePlayer.transform;
    }

    protected void LostGame()
    {
        Debug.Log("Perdeu Jogo");
        FindObjectOfType<GameInstance>()?.FinishSimulation();
        ResetPlayerData();
        SceneManager.LoadScene(4);// reset scene
    }

    protected void WinGame()
    {
        Debug.Log("Ganhou Jogo");
        FindObjectOfType<GameInstance>()?.FinishSimulation();

        WeightedRandomUpgradeBot();

        SceneManager.LoadScene(4); //Reload the same scene again to reset it --> maybe this changes when running ML agents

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
            Debug.LogWarning("Preencha a lista de posi��es e o prefab da rel�quia no Inspector.");
            return;
        }

        int index = UnityEngine.Random.Range(0, possiblePositions.Count);
        GameObject chosenPosition = possiblePositions[index];

        targetRelic = Instantiate(relicPrefab, chosenPosition.transform.position, chosenPosition.transform.rotation);
        SetRelic();
    }

    private void SetRelic()
    {
        playerFollowRelic.target = targetRelic.transform;
        targetRelic.GetComponent<FollowTarget>().target = playerRelicHolder.transform;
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
            Debug.LogWarning("PlayerController n�o encontrado no instancePlayer.");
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
        //equivalant to loseGame Scenario
        LostGame();
    }
}





