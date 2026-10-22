using System.Diagnostics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using Debug = UnityEngine.Debug;

public class BulletController : MonoBehaviour
{
    [Header("Bullet Settings")]
    [SerializeField] protected int damage = 1;
    [SerializeField] protected float velocity = 20f;
    [SerializeField] protected int pierce = 1;
    [SerializeField] protected float maxLifetime = 5f;

    public UnityEvent<bool> HitInfo = new UnityEvent<bool>();


    protected Rigidbody2D rb;
    private Transform shooter;
    private float lifetime;
    private bool hitInfoReported;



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

    private void Update()
    {
        lifetime += Time.deltaTime;
        if (lifetime >= maxLifetime)
        {
            ReportHitInfo(false);
            Destroy(gameObject);
        }
    }



    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (shooter != null && (collision.transform == shooter || collision.transform.IsChildOf(shooter)))
        {
            return;
        }

        if (collision.gameObject.CompareTag("Enemy"))
        {
            ReportHitInfo(true);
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
            ReportHitInfo(false);
            Destroy(gameObject);
        }

    }

    /// <summary>Sets the shooter's transform so the bullet can ignore its owner's colliders.</summary>
    public void SetShooter(Transform shooterTransform)
    {
        shooter = shooterTransform;
    }

    /// <summary>Destroys the bullet without reporting a hit or miss, such as during an episode reset.</summary>
    public void Cancel()
    {
        hitInfoReported = true;
        Destroy(gameObject);
    }

    /// <summary>Invokes HitInfo once with whether this bullet hit an enemy.</summary>
    private void ReportHitInfo(bool success)
    {
        if (hitInfoReported) return;

        hitInfoReported = true;
        HitInfo.Invoke(success);
    }

    /// <summary>Reports a miss if the bullet is destroyed before another outcome is reported.</summary>
    private void OnDestroy()
    {
        ReportHitInfo(false);
    }

    public void GetStats(int targetDamage, float targetVel,int targetPierce)
    {
        this.damage = targetDamage;
        this.velocity = targetVel;
        this.pierce = targetPierce;


    }
}
