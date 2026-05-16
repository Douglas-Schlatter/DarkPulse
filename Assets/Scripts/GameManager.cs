using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{

    [SerializeField]protected GameObject instancePlayer; // depois tem que fazer a mesma estrutura de
                                                         // de get com o player que vai ser um bot -> get by name in scene  _> pbot1 pbot2 ..

    [SerializeField] protected int currentRelics = 0;
    [SerializeField] protected int finalScore;


    //Relic related

    public List<GameObject> possiblePositions;
    public GameObject relicPrefab;
    public GameObject targetRelic;
    public SimpleRotateToTarget playerFollowRelic;
    protected void Awake()
    {
        instancePlayer.GetComponent<PlayerController>().OnPlayerDeath += LostGame;
        instancePlayer.GetComponent<PlayerController>().OnDeliverRelic += WinGame;
    }

    void Start()
    {
        SpawnRandomRelic();

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public Transform GetPlayerTransform()
    {
        return instancePlayer.transform;
    }

    protected void LostGame()
    {
        Debug.Log("Perdeu Jogo");
    }

    protected void WinGame()
    {
        Debug.Log("Ganhou Jogo");
    }

    public void SpawnRandomRelic()
    {
        if (possiblePositions == null || possiblePositions.Count == 0 || relicPrefab == null)
        {
            Debug.LogWarning("Preencha a lista de posições e o prefab da relíquia no Inspector.");
            return;
        }

        int index = Random.Range(0, possiblePositions.Count);
        GameObject chosenPosition = possiblePositions[index];

        targetRelic = Instantiate(relicPrefab, chosenPosition.transform.position,chosenPosition.transform.rotation);
        playerFollowRelic.target = targetRelic.transform;
    }
}
