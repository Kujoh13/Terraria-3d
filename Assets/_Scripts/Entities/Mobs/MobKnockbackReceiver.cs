using UnityEngine;

public class MobKnockbackReceiver : MonoBehaviour, IKnockbackable
{
    private Rigidbody rb;

    public float upwardForce = 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void ApplyKnockback(Vector3 direction, float strength)
    {
        if (rb == null) 
            return;

        Vector3 force = direction * strength;
        force.y = upwardForce;

        rb.linearVelocity = Vector3.zero;
        rb.AddForce(force, ForceMode.Impulse);
    }
}
