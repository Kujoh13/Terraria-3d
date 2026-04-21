using UnityEditor;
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
    private static float checkRange = 1f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float groundCheckValue = 0.6f;
    protected override void Awake() 
    { 
        base.Awake(); 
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
            Vector3 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = new Vector3(direction.x * speed, rb.linearVelocity.y, direction.z * speed);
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
        if (Physics.BoxCast(transform.position, new Vector3(0.6f, 0.4f, 0.6f), transform.forward, Quaternion.identity, checkRange))
        {
            return true;
        }
        return false;
    }

    void TryJump() 
    { 
        if (!IsGrounded()) return; 
        if (Time.time - lastJumpTime < jumpCooldown) return; 
        lastJumpTime = Time.time;
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse); 
    }
    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, groundCheckValue);
    }
}