using System.Data;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class PlayerController : MonoBehaviour
{
    [SerializeField] PlayerData pData;

    //private Vector2 MovementSpeed = new Vector2(pData.velocity, pData.velocity); // 2D Movement speed to have independant axis speed
    [SerializeField] new Rigidbody2D rb; // Local rigidbody variable to hold a reference to the attached Rigidbody2D component
    protected Vector2 inputVector = new Vector2(0.0f, 0.0f);
    protected Vector2 lastInput = new Vector2(0.0f, 0.0f);
    protected Vector2 lastVel = new Vector2(0.0f, 0.0f);

    // Start is called once before the first execution of Update after the MonoBehaviour is created

    //Fov related
    [SerializeField] private FieldOfView fovScript; 
    //ou pegar a pos do mouse


    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        pData.SetFov(fovScript);
        //rb.angularDamping = 0.0f;
        //rb.gravityScale = 0.0f;

    }   

    // Update is called once per frame
    void Update()
    {
        inputVector = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        
    }
    void LateUpdate()
    {
        Move();

    }

    protected void Move()
    {
        //rb.MovePosition(rb.position + (inputVector * pData.speed * Time.fixedDeltaTime));


        StopOnMinVel();
  
        rb.AddForce(inputVector * pData.speed);

        LimitVel();

        lastVel = rb.linearVelocity;
        lastInput = inputVector;
    }

    protected void StopOnMinVel()
    {
        if (inputVector.x == 0)
        {
            if (Mathf.Abs(lastVel.x) < pData.minSpeed)
            {
                //Debug.Log("Entrou if x");
                Vector2 newVel = new Vector2(0, rb.linearVelocity.y);
                rb.linearVelocity = newVel;

            }
        }
        //Debug.Log(Mathf.Abs(lastVel.x));

        if (inputVector.y == 0)
        {
            if (Mathf.Abs(lastVel.y) < pData.minSpeed)
            {
                //Debug.Log("Entrou if y");
                Vector2 newVel = new Vector2(rb.linearVelocity.x, 0);
                rb.linearVelocity = newVel;
            }
        }

    }
    protected void LimitVel()
    {

        if (Mathf.Abs(lastVel.x) > pData.maxSpeed)
        {
            //Debug.Log("Entrou if x");
            
            Vector2 newVel = new Vector2((lastVel.x / Mathf.Abs(lastVel.x))* pData.maxSpeed, rb.linearVelocity.y);
            rb.linearVelocity = newVel;

        }
        
        //Debug.Log(Mathf.Abs(lastVel.x));


        if (Mathf.Abs(lastVel.y) > pData.maxSpeed)
        {
            //Debug.Log("Entrou if y");
            Vector2 newVel = new Vector2(rb.linearVelocity.x, (lastVel.y / Mathf.Abs(lastVel.y)) * pData.maxSpeed);
            rb.linearVelocity = newVel;
        }

    }

    protected void StopInDirectionChange()
    {
        if (lastInput.x > 0 && rb.linearVelocity.x < 0) 
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }
        else if (lastInput.x < 0 && rb.linearVelocity.x > 0)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        if (lastInput.y > 0 && rb.linearVelocity.y < 0) 
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
        }
        else if (lastInput.y < 0 && rb.linearVelocity.y > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
        }
    }
}
