using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour
{
    //
    [SerializeField]protected Transform target;

    protected NavMeshAgent agent;
    protected void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;
    }
    protected void OnEnable()
    {

    }

    void Update()
    {
        agent.SetDestination(target.position);
    }
    public void SetTarget(Transform currentTarget)
    {
        target = currentTarget;
    }
}
