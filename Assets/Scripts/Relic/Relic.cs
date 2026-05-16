using UnityEngine;

public class Relic : MonoBehaviour
{

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            //No futuro colocar um efeito aqui antes
            //Destroy(this.gameObject);
            this.GetComponent<BoxCollider2D>().enabled = false;
            this.GetComponent<FollowTarget>().enabled = true;

        }
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {

    }
}
