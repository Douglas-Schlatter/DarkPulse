using UnityEngine;
using System;
using UnityEngine.AI;


public class EnemyController : MonoBehaviour
{
    //Stats related
    [SerializeField] protected BaseEnemyData enemyData;
    [SerializeField] protected int currentLife;
    [SerializeField] protected float maxDistUntilSuicide;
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
        maxDistUntilSuicide = enemyData.maxDistanceUntilSuicide;

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        agent.speed = enemyData.speed;

    }

    void Update()
    {
        agent.SetDestination(target.position);

        if (IsTooFarAway(maxDistUntilSuicide))
        {
            Die();
        }
    }
    public void SetTarget(Transform currentTarget)
    {
        target = currentTarget;
        agent.SetDestination(target.position);
    }

    public bool IsTooFarAway(float distance)
    {
        if (target == null)
            return false;

        Vector2 currentPosition = transform.position;
        Vector2 targetPosition = target.position;

        float currentDistance = Vector2.Distance(currentPosition, targetPosition);
        //Debug.Log("Current Distance From Target: " + currentDistance);
        return (Vector2.Distance(currentPosition, targetPosition) > distance);
    }


    private void OnTriggerEnter2D(Collider2D collision)
    {

        //Debug.Log(collision.gameObject.gameObject);

        if (collision.gameObject.CompareTag("PlayerBullet"))
        {
            --currentLife;
            if (currentLife <= 0)
            {
                Die();
            }
        }

    }

    private void Die()
    {
        OnDeath?.Invoke();
        OnDeath = null;
        Destroy(this.gameObject);
    }

    public void Despawn()
    {
        // Episode resets should not count despawned enemies as kills.
        OnDeath = null;
        Destroy(gameObject);
    }
}
