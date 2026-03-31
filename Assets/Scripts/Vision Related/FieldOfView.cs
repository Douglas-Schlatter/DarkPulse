using UnityEngine;
using CodeMonkey.Utils;
using UnityEngine.Rendering;
using Unity.VisualScripting;

public class FieldOfView : MonoBehaviour
{
    //Mask Related
    [SerializeField] protected LayerMask layerMask;
    public Mesh mesh;
    //Aim related
    [SerializeField] protected Vector3 origin = Vector3.zero;
    [SerializeField] protected float startingAngle = 0;
    [SerializeField] protected float fov = 90f;
    [SerializeField] protected float viewDistance = 5f;

    private void Awake()
    {

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
        //Cria base mash
        mesh = new Mesh();
        //later maybe add this to player data
        fov = 90f;
        viewDistance = 5f;

        GetComponent<MeshFilter>().mesh = mesh;


    }

    // Update is called once per frame
    void LateUpdate()
    {




        //origin = Vector3.zero;

        int rayCount = 50;

        float angle = startingAngle; // current angle

        float angleIncrease = fov / rayCount;



        Vector3[] vertices = new Vector3[rayCount + 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[rayCount * 3];
    


        vertices[0] = origin;

        int vertexIndex = 1; //0 is the origin
        int triangleIndex = 0;
        for (int i = 0; i <= rayCount; i++)
        {
          
            Vector3 vertex;
            Vector3 angleToVec = UtilsClass.GetVectorFromAngle(angle);

            RaycastHit2D rcHit = Physics2D.Raycast(origin, angleToVec, viewDistance,layerMask);
            //rcHit.
            //Debug.Log(rcHit);
            if (rcHit.collider == null)
            {
                //no hit
                vertex = origin + angleToVec * viewDistance; // set to view distance
            }
            else
            {

                //hit obj!

                vertex = rcHit.point;
                //Debug.Log("Num " + vertexIndex + ": " + vertex);
            }



            //Vector3 vertex = origin + UtilsClass.GetVectorFromAngle(angle) * viewDistance;

            vertices[vertexIndex] = vertex;

            if (i > 0)
            {
                triangles[triangleIndex + 0] = 0;
                triangles[triangleIndex + 1] = vertexIndex - 1;
                triangles[triangleIndex + 2] = vertexIndex;
                triangleIndex += 3;
            }

            vertexIndex++;


            angle -= angleIncrease;
        }

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.bounds = new Bounds(origin, Vector3.one * 1000f); // depending on th size of th project, this number may need to be expand3ed (if the fov is dissapearing after some distance form the middle of the project)
    }


    public void SetOrigin(Vector3 targetOrigin)
    {
        this.origin = targetOrigin;
    }

    public void SetAimDirection(Vector2 aimDirection)
    {
        startingAngle = UtilsClass.GetAngleFromVector2Float(aimDirection) + fov/2f; //had to change because i am calculating the up vector
    }

    public void SetFov(float targetFov)
    {
        fov = targetFov;
    }

    public void SetViewDistance(float targetDist)
    {
        viewDistance = targetDist;
    }

    public void PDataSets(float targetStartingAngle,float targetFov, float targetViewDistance)
    {
        this.fov = targetFov;
        this.viewDistance = targetViewDistance;
        this.startingAngle = targetStartingAngle;
    }

}
