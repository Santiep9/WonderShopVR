using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Hammer : MonoBehaviour
{
    [SerializeField] AnvilMachine anvil;
    [Tooltip("Collider de la cabeza del martillo. Si está vacío vale cualquier parte.")]
    [SerializeField] Collider head;
    [Tooltip("Velocidad mínima de impacto (m/s) para contar como golpe.")]
    [SerializeField] float minHitSpeed = 1.5f;
    [Tooltip("Segundos mínimos entre golpes, para que un solo golpe no cuente dos veces.")]
    [SerializeField] float cooldown = 0.4f;

    float lastHitTime = -10f;

    void OnCollisionEnter(Collision collision)
    {
        if (anvil == null) return;
        if (Time.time - lastHitTime < cooldown) return;
        if (collision.relativeVelocity.magnitude < minHitSpeed) return;

        var item = collision.collider.GetComponentInParent<Item>();
        if (item == null) return;

        if (head != null)
        {
            bool headHit = false;
            foreach (var c in collision.contacts)
                if (c.thisCollider == head) { headHit = true; break; }
            if (!headHit) return;
        }

        lastHitTime = Time.time;
        anvil.RegisterStrike(item, collision.GetContact(0).point);
    }
}
