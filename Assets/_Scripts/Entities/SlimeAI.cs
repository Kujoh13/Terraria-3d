using UnityEngine;

public class SlimeAI : Mob
{
    public float jumpForce = 5f;
    private float lastJumpTime;
    public float jumpCooldown = 2f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float groundCheckValue = 0.6f;

    protected override void Start()
    {
        base.Start();
    }

    protected void FixedUpdate()
    {
        LookAtPlayer();
        Move();
    }
    private void Move()
    {
        //Debug.Log($"grounded = {IsGrounded()} can take dame = {health.CanTakeDamage()}");
        if (health.CanTakeDamage() && IsGrounded())
        {
            if (Time.time - lastJumpTime < jumpCooldown)
                return;

            Vector3 direction = player.position - transform.position;
            direction.y = 0f;
            direction.Normalize();

            // Preserve existing Y velocity
            Vector3 jumpVelocity =
                direction * speed +
                Vector3.up * jumpForce;

            rb.linearVelocity = jumpVelocity;

            lastJumpTime = Time.time;
        }
    }

    private bool IsGrounded()
    {
        return Physics.BoxCast(transform.position, new Vector3(0.45f, 0.01f, 0.45f), Vector3.down, Quaternion.identity, groundCheckValue, groundMask);
    }
}
