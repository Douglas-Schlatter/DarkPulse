using UnityEngine;
using CodeMonkey.Utils;

public class FieldOfView : MonoBehaviour
{

    private void Awake()
    {

    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Cria base mash
        Mesh mesh = new Mesh();

        GetComponent<MeshFilter>().mesh = mesh;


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
            Vector3 vertex = origin + UtilsClass.GetVectorFromAngle(angle) * viewDistance;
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

    // Update is called once per frame
    void Update()
    {
        
    }
}
