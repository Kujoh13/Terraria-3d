using UnityEngine;

public class FlyingAI : Mob
{
    public float acceleration = 1f;
    public float maxSpeed = 12f;

    protected override void Start()
    {
        base.Start();
        speed = 0f;
        rb.useGravity = false;
    }

    protected void FixedUpdate()
    {
        LookAtPlayer();
        Move();
    }
    private void Move()
    {
        Vector3 direction = player.position - transform.position;
        direction.Normalize();
        rb.linearVelocity = direction * speed;
        speed += acceleration * Time.fixedDeltaTime;
    }

    public override void LookAtPlayer()
    {
        Vector3 direction = player.position - transform.position;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = targetRotation;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        speed = 0f;
        rb.linearVelocity = Vector3.zero;
    }
}
