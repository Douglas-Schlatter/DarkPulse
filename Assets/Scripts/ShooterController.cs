using UnityEngine;

public class ShooterController : MonoBehaviour
{
    protected bool aiming = false;

    [SerializeField] private FieldOfView fovScript; // TODO mudar para um get component in scene
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            aiming = !aiming;
            //TODO mudar para logica de eventos depois as comunicações entre scripts
            if (aiming)
            {
                fovScript.SetFov(45f);
                fovScript.SetViewDistance(10f);
            }
            else
            {
                fovScript.SetFov(90f);
                fovScript.SetViewDistance(5f);
            }
           
        }
    }
}
