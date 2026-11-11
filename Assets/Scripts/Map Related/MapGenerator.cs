using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// TODO: Review relic spawning behavior.
public class MapGenerator : MonoBehaviour
{
    [Header("Target prefab")]
    public GameObject targetPrefab;

    [Header("Relic prefab")]
    public GameObject relicPrefab;

    [Header("Grid settings")]
    public int xCount = 3;
    public int yCount = 3;
    public float spacing = 20f;

    [Header("Spawned relic")]
    [SerializeField]protected GameObject targetRelic;

    public List<Vector2Int> validPoints;

    protected void Awake()
    {
        GenerateMap();
    }

    public IEnumerator RegenerateMap()
    {
        targetRelic = null;

        for (int childIndex = transform.childCount - 1; childIndex >= 0; childIndex--)
        {
            Destroy(transform.GetChild(childIndex).gameObject);
        }

        // Allow Destroy to complete before building the replacement map.
        yield return null;

        GenerateMap();
    }

    private void GenerateMap()
    {
        if (targetPrefab == null)
        {
            Debug.LogWarning("GenerateRandomRooms: target prefab not assigned.");
            return;
        }

        Vector3 origin = transform.position;

        float halfX = (xCount - 1) / 2f;
        float halfY = (yCount - 1) / 2f;

        for (int x = 0; x < xCount; x++)
        {
            for (int y = 0; y < yCount; y++)
            {
                float offsetX = (x - halfX) * spacing;
                float offsetY = (y - halfY) * spacing;

                Vector3 spawnPosition = origin + new Vector3(offsetX, offsetY, 0f);
                Instantiate(targetPrefab, spawnPosition, Quaternion.identity, transform);
            }
        }

        SpawnRelicAtValidPoint(origin);
    }

    protected void SpawnRelicAtValidPoint(Vector3 origin)
    {
        if (relicPrefab == null)
        {
            return;
        }

        validPoints = GetValidMapPoints();
        if (validPoints.Count == 0)
        {
            Debug.LogWarning("MapGenerator has no valid relic spawn points.");
            return;
        }

        int index = Random.Range(0, validPoints.Count);
        Vector2Int chosenPoint = validPoints[index];
        //Debug.Log("Chosen Point" + chosenPoint);
        //float halfX = (xCount - 1) / 2f;
        //float halfY = (yCount - 1) / 2f;

        Vector2 offset = GetOffset(chosenPoint);



        Vector3 spawnPosition = origin + new Vector3(offset.x, offset.y, 0f);
        targetRelic = Instantiate(relicPrefab, spawnPosition, Quaternion.identity, transform);
    }

    protected Vector2 GetOffset(Vector2Int chosenPoint)
    {
        if (chosenPoint.x >0 && chosenPoint.y > 0)
        {
            float offsetX = ((chosenPoint.x) * spacing/2) + spacing / 2;
            float offsetY = ((chosenPoint.y) * spacing/2) + spacing / 2;
            return new Vector2(offsetX, offsetY);
        }
        else if(chosenPoint.x > 0 && chosenPoint.y < 0)
        {
            float offsetX = ((chosenPoint.x) * spacing / 2) + spacing / 2;
            float offsetY = ((chosenPoint.y) * spacing / 2) - spacing / 2;
            return new Vector2(offsetX, offsetY);
        }
        else if (chosenPoint.x < 0 && chosenPoint.y > 0)
        {
            float offsetX = ((chosenPoint.x) * spacing / 2) - spacing / 2;
            float offsetY = ((chosenPoint.y) * spacing / 2) + spacing / 2;
            return new Vector2(offsetX, offsetY);
        }
        else
        {
            float offsetX = ((chosenPoint.x) * spacing / 2) - spacing / 2;
            float offsetY = ((chosenPoint.y) * spacing / 2) - spacing / 2;
            return new Vector2(offsetX, offsetY);
        }
    }

    protected List<Vector2Int> GetValidMapPoints()
    {
        int xMax = xCount - 1;
        int yMax = yCount - 1;

        //included only corners
        return new List<Vector2Int>
        {
            new Vector2Int(xMax, yMax),


            new Vector2Int(-xMax, yMax),


            new Vector2Int(xMax, -yMax),


            new Vector2Int(-xMax, -yMax)
        };
    }

    public GameObject GetCurrentRelic()
    {
        return targetRelic;
    }
}
