using UnityEngine;

public class ShooterController : MonoBehaviour
{
    protected bool aiming = false;

    [SerializeField] protected FieldOfView fovScript; // TODO mudar para um get component in scene // -> não da terão multiplos bots na scene
    [SerializeField] protected PlayerData pData;
    // Start is called once before the first execution of Update after the MonoBehaviour is created


    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            /*
             //OLD CODE --> change to execute in pDAta with updated same place variables]
             
            aiming = !aiming;
            //TODO mudar para logica de eventos depois as comunicações entre scripts -> não da por que precisa de passagem de valor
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

             */
            aiming = !aiming;
            pData.UpdateAimDownSights(fovScript, aiming);

        }
    }
}
