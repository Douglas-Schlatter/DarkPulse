using System;
using UnityEngine;

public class RotateToTarget : MonoBehaviour
{

    //Look at related
    public Camera targetCamera;
    public Transform targetToLookAt;
    protected Vector2 direction;
    protected Vector3 mousePosition;
    [SerializeField] protected Transform targetTransform; // --> preenchido pelo editor
    [SerializeField] protected FieldOfView viewScript;

    [SerializeField] protected bool lookAtCursor = true;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void LateUpdate()
    {
        if (targetTransform == null || viewScript == null)
        {
            return;
        }

        if (lookAtCursor)
        {
            LookAtCursor();
        }
        else
        {
            LookAtTarget();
        }

    }



    protected void LookAtCursor()
    {
        //Debug.Log(Input.mousePosition);
        mousePosition = Input.mousePosition;
        //mousePosition.z = Mathf.Abs(Camera.main.transform.position.z);
        
        mousePosition = targetCamera.ScreenToWorldPoint(Input.mousePosition);
        //Debug.Log(mousePosition);
        //direction = new Vector2(mousePosition.x -);

        direction = new Vector2(mousePosition.x - targetTransform.position.x, mousePosition.y - targetTransform.position.y);
        targetTransform.up = direction;
        viewScript.SetAimDirection(direction);
        viewScript.SetOrigin(transform.position);
    }


    protected virtual void LookAtTarget()
    {
        if (targetToLookAt == null || targetTransform == null || viewScript == null)
        {
            return;
        }

        direction = new Vector2(targetToLookAt.position.x - targetTransform.position.x, targetToLookAt.position.y - targetTransform.position.y);
        targetTransform.up = direction;
        viewScript.SetAimDirection(direction);
        viewScript.SetOrigin(transform.position);
    }

    public virtual void SetTargetToLookAt(Transform target) 
    {
        this.targetToLookAt = target;
    }
}
