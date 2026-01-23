using UnityEngine;
using CodeMonkey.Utils;

public class FieldOfView : MonoBehaviour
{

    public Mesh mesh;

    private void Awake()
    {

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Cria base mash
        mesh = new Mesh();

        GetComponent<MeshFilter>().mesh = mesh;

    }

    // Update is called once per frame
    void Update()
    {


        //later maybe add this to player data
        float fov = 90f;

        Vector3 origin = Vector3.zero;

        int rayCount = 50;

        float angle = 0f; // current angle

        float angleIncrease = fov / rayCount;

        float viewDistance = 5f;



        Vector3[] vertices = new Vector3[rayCount + 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[rayCount * 3];


        vertices[0] = origin;

        int vertexIndex = 1; //0 is the origin
        int triangleIndex = 0;
        for (int i = 0; i <= rayCount; i++)
        {
            //STOPED ATT  11 MIN NOT WORKING AT CODE MONKEY VIDEO
            Vector3 vertex;
            Vector3 angleToVec = UtilsClass.GetVectorFromAngle(angle);

            RaycastHit2D rcHit = Physics2D.Raycast(origin, angleToVec, viewDistance);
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
    }
}
