using System;
using UnityEngine;

public class PlayerInput : MonoBehaviour
{
    public event Action OnMouseLeftClick, OnMouseRightClick, OnStartGrapple, OnStopGrapple;

    public bool RunningPressed {  get; private set; }   
    public Vector3 MovementInput { get; private set; }
    public Vector2 MousePosition { get; private set; }
    public bool IsJumping {  get; private set; }
    public bool JumpPressedThisFrame { get; private set; }

    public bool IsGrappling { get; private set; }


    private void Update()
    {
        GetMouseClick();
        GetMousePosition();
        GetMovementInput();
        GetJumpInput();
        GetRunInput();
        GetHookInput();
    }

    private void GetHookInput()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (IsGrappling == false)
            {
                IsGrappling = true;
                OnStartGrapple?.Invoke();
                Debug.Log("grapple true");
            }
            else
            {
                IsGrappling = false;
                OnStopGrapple?.Invoke();
                Debug.Log("grapple false");
            }
        }
    }

    private void GetRunInput()
    {
        RunningPressed = Input.GetKey(KeyCode.LeftShift);
    }

    private void GetJumpInput()
    {
        JumpPressedThisFrame = Input.GetButtonDown("Jump");
        IsJumping = Input.GetButton("Jump");
        if (IsGrappling == true && JumpPressedThisFrame)
        {
            IsGrappling = false;
            OnStopGrapple?.Invoke();
            Debug.Log("grapple false");
        }
    }

    private void GetMouseClick()
    {
        if (Input.GetMouseButtonDown(0))
        {
            OnMouseLeftClick?.Invoke();
        }
        if (Input.GetMouseButtonDown(1))
        {
            OnMouseRightClick?.Invoke();
        }
    }

    private void GetMovementInput() 
    { 
        MovementInput = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical")); 
    }
    private void GetMousePosition() 
    { 
        MousePosition = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")); 
    }
}
