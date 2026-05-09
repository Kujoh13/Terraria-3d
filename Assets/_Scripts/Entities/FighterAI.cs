using UnityEngine;
public class FighterAI : Mob 
{ 
    private Vector3 lastPosition; 
    private float stuckTimer = 0f; 
    public float stuckThreshold = 0.1f; 
    public float stuckTime = 1.5f; 
    public float jumpForce = 5f; 
    private float lastJumpTime; 
    public float jumpCooldown = 2f;
    private static float checkRange = 0.5f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float groundCheckValue = 0.6f;
    private Vector3 direction;

    protected override void Start()
    {
        base.Start();
        lastPosition = transform.position;
    }

    protected void FixedUpdate() 
    { 
        LookAtPlayer(); 
        CheckIfStuck(); 
        Move(); 
    } 
    private void Move() 
    {
        if (health.CanTakeDamage() && CheckInfront() == false)
        {
            direction = (player.position - transform.position);
            direction.y = 0f;
            direction.Normalize();
            Vector3 velocity = new Vector3(direction.x * speed, rb.linearVelocity.y, direction.z * speed);
            rb.linearVelocity = velocity;
        }
    } 
    private void CheckIfStuck() 
    { 
        Vector3 current = transform.position; 
        current.y = 0; 
        Vector3 last = lastPosition; 
        last.y = 0; 
        float distanceMoved = Vector3.Distance(current, last); 
        if (distanceMoved < stuckThreshold) 
        { 
            stuckTimer += Time.fixedDeltaTime; 
            if (stuckTimer >= stuckTime) 
            { 
                TryJump(); 
                stuckTimer = 0f; 
            } 
        } 
        else 
        { 
            stuckTimer = 0f; 
        } 
        lastPosition = transform.position; 
    } 

    private bool CheckInfront()
    {
        if (Physics.BoxCast(transform.position, new Vector3(0.5f, 0.95f, 0.01f), direction, Quaternion.identity, checkRange, groundMask))
        {
            return true;
        }
        return false;
    }

    void TryJump() 
    { 
        if (!IsGrounded()) return; 
        if (Time.time - lastJumpTime < jumpCooldown) return; 

        Vector3 velocity = rb.linearVelocity;
        velocity.y = jumpForce;
        rb.linearVelocity = velocity;

        lastJumpTime = Time.time;
    }
    private bool IsGrounded()
    {
        return Physics.BoxCast(transform.position, new Vector3(0.45f, 0.01f, 0.45f), Vector3.down, Quaternion.identity, groundCheckValue, groundMask);
    }
}