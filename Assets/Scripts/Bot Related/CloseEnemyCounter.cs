using System.Collections.Generic;
using UnityEngine;

public class CloseEnemyCounter : MonoBehaviour
{
    [SerializeField] protected List<GameObject> enemiesNearby = new List<GameObject>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public int GetCloseEnemyCount()
    {
        return enemiesNearby.Count;
    }


    public (GameObject gameObject, float distance) GetClosestEnemy()
    {
        if (enemiesNearby.Count == 0)
        {
            return (null, -1);
        }
        else
        {
            float currentMinDist = float.PositiveInfinity;
            GameObject target = null;
            Vector2 currentLocation = new Vector2(this.gameObject.transform.position.x, this.gameObject.transform.position.y);
            foreach (GameObject e in enemiesNearby)
            {
                Vector2 convertion = new Vector2(e.transform.position.x, e.transform.position.y);
                float currentDist = Vector2.Distance(currentLocation, convertion);
                if (currentDist < currentMinDist)
                {
                    currentMinDist = currentDist;
                    target = e;
                }
            }
            return (target, currentMinDist);
        }
    }


    void OnTriggerEnter2D(Collider2D collision)
    {

        if (collision.gameObject.CompareTag("Enemy"))
        {
            enemiesNearby.Add(collision.gameObject);
        }
    }

    void OnTriggerExit2D(Collider2D collision)
    {

        if (collision.gameObject.CompareTag("Enemy"))
        {
            enemiesNearby.Remove(collision.gameObject);
        }
    }

}
