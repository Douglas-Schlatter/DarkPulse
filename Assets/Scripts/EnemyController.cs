using UnityEngine;
using System;
using UnityEngine.AI;
using TMPro.EditorUtilities;

public class EnemyController : MonoBehaviour
{
    //Stats related
    [SerializeField] protected BaseEnemyData enemyData;
    [SerializeField] protected int currentLife;
    //Mov related
    [SerializeField] protected Transform target;
    [SerializeField] protected NavMeshAgent agent;

    public event Action OnDeath;

    protected void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }
    protected void Start()
    {
        
        agent.updateRotation = false;
        agent.updateUpAxis = false;
    }
    protected void OnEnable()
    {
        currentLife = enemyData.life;
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        agent.speed = enemyData.speed;
    }

    void Update()
    {
        agent.SetDestination(target.position);
    }
    public void SetTarget(Transform currentTarget)
    {
        target = currentTarget;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {

        //Debug.Log(collision.gameObject.gameObject);

        if (collision.gameObject.CompareTag("PlayerBullet"))
        {
            --currentLife;
            if (currentLife <= 0)
            {
                OnDeath?.Invoke();
                OnDeath = null;
                Destroy(this.gameObject);
            }
        }

    }
}
