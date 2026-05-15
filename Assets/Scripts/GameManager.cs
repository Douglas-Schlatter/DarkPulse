using UnityEngine;

public class GameManager : MonoBehaviour
{

    [SerializeField]protected GameObject instancePlayer; // depois tem que fazer a mesma estrutura de
                                                         // de get com o player que vai ser um bot -> get by name in scene  _> pbot1 pbot2 ..

    [SerializeField] protected int currentRelics = 0;
    [SerializeField] protected int finalScore;
    protected void Awake()
    {
        instancePlayer.GetComponent<PlayerController>().OnPlayerDeath += LostGame;
        instancePlayer.GetComponent<PlayerController>().OnDeliverRelic += WinGame;
    }

    void Start()
    {
        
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
}
