using System.Diagnostics;
using Unity.VisualScripting;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class BulletController : MonoBehaviour
{
    [Header("Bullet Settings")]
    [SerializeField] protected int damage = 1;
    [SerializeField] protected float velocity = 20f;
    [SerializeField] protected int pierce = 1;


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



    private void OnTriggerEnter2D(Collider2D collision)
    {
        
        //Debug.Log(collision.gameObject.gameObject);

        if (collision.gameObject.CompareTag("Enemy"))
        {
            // Aqui você pode acessar collision.gameObject para aplicar dano se necessário
            // Exemplo: collision.gameObject.GetComponent<Enemy>().TakeDamage(damage);
            --pierce;
            if (pierce <= 0)
            {
             //   Debug.LogWarning("HIT ENEMY");
                Destroy(this.gameObject);
            }
        }

        if (collision.gameObject.CompareTag("Obstacle"))
        {

           // Debug.LogWarning("OBS HIT");
            Destroy(this.gameObject); // Destroi a bala ao colidir
        }
    }

    public void GetStats(int targetDamage, float targetVel,int targetPierce)
    {
        this.damage = targetDamage;
        this.velocity = targetVel;
        this.pierce = targetPierce;


    }
}