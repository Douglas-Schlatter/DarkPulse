using System.Collections.Generic;
using System;
using UnityEngine;
using System.Collections;
using NavMeshPlus.Components;

public class SpawnManager : MonoBehaviour, ILogable
{
    //adm related
    protected GameManager gm;
    [SerializeField] protected string gmName = "GameManager"; // Depois quando criarmos varias instancias de 
                                                              // de jogo teremos gm1 gm2 gm3 .. dai temos que pegar diferentes
    [SerializeField] protected NavMeshSurface playerSurface;
    [SerializeField] protected NavMeshSurface enemySurface;
    //Spawn Related
    [SerializeField] protected List<GameObject> spawnLocations;
    List<EnemyController> enemiesAlive; // se usar eventos teoricamente ainda n�o precisa disso
    [SerializeField] protected int currentDifficulty = 0;
    [SerializeField] protected int targetDifficulty = 5;
    [SerializeField] protected int currentScore = 0;

    [SerializeField] protected GameObject baseEnemyObj; //o ideal seria ele ter uma lista de enemySo cada um deles contendo prefab e dificuldade
                                                        // assim ele sabe o que esta espwanando e te o que precisa para spawna-lo n�o o inverso

    //wave related
    [SerializeField] private float timeBetweenWaves = 60f; // 2 minutos

    //Enemy related
    [SerializeField] protected BaseEnemyData baseEnemyData; // preenchido pelo editor
    [SerializeField] protected BaseEnemyData runtimeEnemyData;


    private float spawnTimer;
    //Event related

   // public static event Action<int> OnChangeEnemyHealth;
    public event Action OnEnemyDeath;

    protected void Awake()
    {
        try
        {
            gm = GameObject.Find(gmName).GetComponent<GameManager>();
        }
        catch (System.Exception)
        {
            Debug.Log("Game Manager: " + gmName + "nao encontrato");
            throw;
        }
        OnEnemyDeath += enemyDeath;
       
    }

    void Start()
    {
        playerSurface.BuildNavMesh();
        enemySurface.BuildNavMesh();
        SpawnWave();
        if (runtimeEnemyData == null)
        {
            BaseEnemyData target = ScriptableObject.CreateInstance<BaseEnemyData>();
            runtimeEnemyData = target;

        }
        //StartCoroutine(spawnWithDelay());
    }

    public void PrepareForEpisodeReset()
    {
        EnemyController[] activeEnemies = FindObjectsOfType<EnemyController>();
        //OnChangeEnemyHealth = null; // clears event
        foreach (EnemyController enemy in activeEnemies)
        {
            
            enemy.Despawn();
        }

        if (spawnLocations == null)
        {
            spawnLocations = new List<GameObject>();
        }
        else
        {
            spawnLocations.Clear();
        }
        currentDifficulty = 0;
        currentScore = 0;
        spawnTimer = 0f;
    }

    public void StartEpisodeAfterMapReset()
    {
        playerSurface.BuildNavMesh();
        enemySurface.BuildNavMesh();
        SpawnWave();
    }
    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= timeBetweenWaves)
        {

            SpawnWave();
        }
    }

    void FixedUpdate()
    {
        //SpawnWave();
    }
    protected void SpawnWave()
    {
        spawnTimer = 0f;

        foreach (GameObject loc in spawnLocations)
        {
            if (currentDifficulty < targetDifficulty)
            {
                if (loc.GetComponent<SpawnPoint>().currentState == SpawnPoint.spawnPointStates.On)
                {
                    //put location on cooldown
                    loc.GetComponent<SpawnPoint>().EnterCooldown();
                    SpawnEnemy(loc.transform, baseEnemyObj);
                }
            }
            else
            {
                return;
            }
        }
    }
    protected void SpawnEnemy(Transform location, GameObject enemyObj)
    {

        GameObject targetEnemy = Instantiate(enemyObj, location.position, Quaternion.identity);
        EnemyController enemyCont = targetEnemy.GetComponent<EnemyController>();
        enemyCont.baseEnemyData = runtimeEnemyData;
        enemyCont.InitalizeVars();
        enemyCont.SetTarget(gm.GetPlayerTransform());
        //enemyCont.baseEnemyData = runtimeEnemyData;
        enemyCont.OnDeath += enemyDeath;
        ++currentDifficulty;
    }
    protected void enemyDeath()
    {
        --currentDifficulty;
        ++currentScore;

    }
    private IEnumerator spawnWithDelay()
    {
        //um macete pq n tava spawnando assim que come�a o jogo
        yield return new WaitForSeconds(1);
        playerSurface.BuildNavMesh();
        enemySurface.BuildNavMesh();
        //yield return new WaitForSeconds(4);
        //SpawnWave();
    }
    public IReadOnlyDictionary<string, object> GetLoggableVariables()
    {
        return new Dictionary<string, object>
        {
            ["currentDifficulty"] = currentDifficulty,
            ["targetDifficulty"] = targetDifficulty,
            ["currentScore"] = currentScore
        };
    }

    public int getScore()
    {
        return currentScore;
    }
    public void AddSpawnPoint(GameObject targetSP)
    {
        if (spawnLocations == null)
        {
            spawnLocations = new List<GameObject>();
        }

        spawnLocations.Add(targetSP);
    }

    public void UpdateTargetDifficulty(int targetDelta)
    {
        if ((targetDifficulty + targetDelta) < 0)
        {
            Debug.LogWarning("AID is trying to set target difficulty below zero.");
        }
        else
        {
            targetDifficulty += targetDelta;
        }
    }

    public void UpdateWaveInterval(float targetDelta)
    {
        if ((timeBetweenWaves + targetDelta) < 0f)
        {
            Debug.LogWarning("AID is trying to set the wave interval below zero.");
        }
        else
        {
            timeBetweenWaves += targetDelta;
        }
    }

    public void UpdateEnemyHealth(int targetDelta)
    {
            //aid capture event

        if ((runtimeEnemyData.life + targetDelta) < 0)
        {
            Debug.LogWarning("AID is trying to set enemy health below zero.");
        }
        else
        {

            runtimeEnemyData.life += targetDelta;
        }
     }



}

