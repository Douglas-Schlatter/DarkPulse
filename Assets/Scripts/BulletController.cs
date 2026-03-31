using UnityEngine;

public class BulletController : MonoBehaviour
{
    [Header("Bullet Settings")]
    protected int damage = 1;
    protected float velocity = 20f;


    protected Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            //rb.gravi
        }

        // Aplica a velocidade inicial na direção definida
        rb.linearVelocity = this.transform.up * velocity;
    }



    private void OnCollisionEnter2D(Collision2D collision)
    {
        
        Debug.Log(collision.gameObject.gameObject);

        if (collision.gameObject.CompareTag("Enemy") || collision.gameObject.CompareTag("Obstacle"))
        {
            // Aqui você pode acessar collision.gameObject para aplicar dano se necessário
            // Exemplo: collision.gameObject.GetComponent<Enemy>().TakeDamage(damage);
            
            Destroy(gameObject); // Destroi a bala ao colidir
        }
    }
}