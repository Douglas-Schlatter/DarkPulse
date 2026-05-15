using UnityEngine;
using System.Collections;
public class SpawnPoint : MonoBehaviour
{
    public spawnPointStates currentState = spawnPointStates.On;
    [SerializeField] protected float cooldownTime = 3f;
    protected Coroutine cooldownCoroutine;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        //Debug.Log(collision.gameObject.tag);
        if (collision.gameObject.CompareTag("ActiveSpawnArea"))
        {
            if (currentState != spawnPointStates.Charging)
            {
                currentState = spawnPointStates.On;
            }
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("ActiveSpawnArea"))
        {
            if (currentState != spawnPointStates.Charging)
            {
                currentState = spawnPointStates.On;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("ActiveSpawnArea"))
        {
            if (currentState != spawnPointStates.Charging)
            {
                currentState = spawnPointStates.Off;
            }
        }
    }

    public void EnterCooldown()
    {
        // Prevent multiple cooldown coroutines running at the same time
        if (cooldownCoroutine != null)
        {
            StopCoroutine(cooldownCoroutine);
        }

        cooldownCoroutine = StartCoroutine(CooldownCoroutine());
    }

    private IEnumerator CooldownCoroutine()
    {
        currentState = spawnPointStates.Charging;

        yield return new WaitForSeconds(cooldownTime);

        currentState = spawnPointStates.Off;

        cooldownCoroutine = null;
    }
    public enum spawnPointStates {On,Off,Charging }
}
