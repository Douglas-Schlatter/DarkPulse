using UnityEngine;

public class Relic : MonoBehaviour
{
     

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
           //No futuro colocar um efeito aqui antes
            Destroy(this);
        }
    }
}
