using UnityEngine;

public class SimpleRotateToTarget : MonoBehaviour
{
    [Header("Objeto alvo para olhar")]
    public Transform target;

    void Update()
    {
        if (target == null) return;

        Vector2 direction = (Vector2)target.position - (Vector2)transform.position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }
}