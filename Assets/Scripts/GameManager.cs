using UnityEngine;

public class GameManager : MonoBehaviour
{

    [SerializeField]protected GameObject instancePlayer; // depois tem que fazer a mesma estrutura de
                                                         // de get com o player que vai ser um bot -> get by name in scene  _> pbot1 pbot2 ..

    protected void Awake()
    {
        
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
}
