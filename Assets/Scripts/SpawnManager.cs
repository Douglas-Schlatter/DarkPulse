using System.Collections.Generic;
using System;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    //adm related
    protected GameManager gm;
    [SerializeField] protected string gmName = "GameManager"; // Depois quando criarmos varias instancias de 
                                             // de jogo teremos gm1 gm2 gm3 .. dai temos que pegar diferentes

    //Spawn Related
    [SerializeField] protected List<GameObject> spawnLocations;
    List<EnemyController> enemiesAlive; // se usar eventos teoricamente ainda não precisa disso
    [SerializeField] protected int currentDifficulty = 0;
   

    [SerializeField]protected GameObject baseEnemyObj; //o ideal seria ele ter uma lista de enemySo cada um deles contendo prefab e dificuldade
                                                       // assim ele sabe o que esta espwanando e te o que precisa para spawna-lo não o inverso

    //Event related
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
        
    }


    void Update()
    {
        SpawnWave();
    }
    protected void SpawnWave()
    {
        foreach (GameObject loc in spawnLocations)
        {
            if (loc.GetComponent<SpawnPoint>().currentState == SpawnPoint.spawnPointStates.On)
            {
                SpawnEnemy(loc.transform, baseEnemyObj);
            }

        }
    }
    protected void SpawnEnemy(Transform location,GameObject enemyObj)
    {
        GameObject targetEnemy = Instantiate(enemyObj, location.position, Quaternion.identity);
        EnemyController enemyCont = targetEnemy.GetComponent<EnemyController>();
        enemyCont.SetTarget(gm.GetPlayerTransform());
        ++currentDifficulty; 
    }
    protected void enemyDeath()
    {
        --currentDifficulty; 
    }
}
