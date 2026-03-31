using UnityEngine;

public class RotateToTarget : MonoBehaviour
{

    //Look at related
    public Camera targetCamera;
    Vector2 direction;
    Vector3 mousePosition;
    [SerializeField] protected Transform targetTransform; // --> preenchido pelo editor
    [SerializeField] protected FieldOfView viewScript;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void LateUpdate()
    {
        LookAtCursor();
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
}
