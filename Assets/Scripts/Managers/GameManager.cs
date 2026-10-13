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

    [SerializeField] PlayerData startPlayerData;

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
        SceneManager.LoadScene(0);
    }

    protected void WinGame()
    {
        Debug.Log("Ganhou Jogo");
        FindObjectOfType<GameInstance>()?.FinishSimulation();
        SceneManager.LoadScene(3);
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

        playerController.pData.life = startPlayerData.life;
        playerController.pData.damageCooldown = startPlayerData.damageCooldown;
        playerController.pData.rData = startPlayerData.rData;
        playerController.pData.speed = startPlayerData.speed;
        playerController.pData.minSpeed = startPlayerData.minSpeed;
        playerController.pData.maxSpeed = startPlayerData.maxSpeed;
        playerController.pData.baseStartingAngle = startPlayerData.baseStartingAngle;
        playerController.pData.baseFov = startPlayerData.baseFov;
        playerController.pData.baseViewDistance = startPlayerData.baseViewDistance;
        playerController.pData.aimAngle = startPlayerData.aimAngle;
        playerController.pData.aimFov = startPlayerData.aimFov;
        playerController.pData.aimViewDistance = startPlayerData.aimViewDistance;
        playerController.pData.bulletSpeed = startPlayerData.bulletSpeed;
        playerController.pData.bulletDamage = startPlayerData.bulletDamage;
        playerController.pData.bulletPierce = startPlayerData.bulletPierce;
        playerController.pData.bulletQuantity = startPlayerData.bulletQuantity;
        playerController.pData.bulletObj = startPlayerData.bulletObj;
    }
}



