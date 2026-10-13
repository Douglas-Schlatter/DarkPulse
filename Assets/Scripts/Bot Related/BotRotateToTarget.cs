using UnityEngine;

public class BotRotateToTarget : RotateToTarget
{
    public Vector3 targetToLookAtVector;

    public bool lookingAtEnemy = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    protected override void LookAtTarget()
    {
        if (!lookingAtEnemy)
        {
            base.LookAtTarget();
        }
        else 
        {
            if (targetTransform == null || viewScript == null)
            {
                return;
            }

            direction = new Vector2(targetToLookAtVector.x - targetTransform.position.x, targetToLookAtVector.y - targetTransform.position.y);
            targetTransform.up = direction;
            viewScript.SetAimDirection(direction);
            viewScript.SetOrigin(transform.position);

        }

    }

    public  void SetTargetToLookAt(Vector3 target)
    {
        lookingAtEnemy = true;
        targetToLookAtVector = target;
    }

    public override void SetTargetToLookAt(Transform target)
    {
        lookingAtEnemy = false;
        base.SetTargetToLookAt(target);
    }
}
