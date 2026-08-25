using System;
using UnityEngine;

public class PlayerInput : MonoBehaviour
{
    public event Action OnMouseLeftClick, OnMouseRightClick;

    public bool RunningPressed {  get; private set; }   
    public Vector3 MovementInput { get; private set; }
    public Vector2 MousePosition { get; private set; }
    public bool JumpPressedThisFrame { get; private set; }
    public bool JumpStartThisFrame {  get; private set; }
    public bool GrappleStartThisFrame { get; private set; }

    private void Update()
    {
        GetMouseClick();
        GetMousePosition();
        GetMovementInput();
        GetJumpInput();
        GetRunInput();
        GetGrappleInput();
    }

    private void GetGrappleInput()
    {
        GrappleStartThisFrame = Input.GetKeyDown(KeyCode.E);
    }

    private void GetRunInput()
    {
        RunningPressed = Input.GetKey(KeyCode.LeftShift);
    }

    private void GetJumpInput()
    {
        JumpStartThisFrame = Input.GetButtonDown("Jump");
        JumpPressedThisFrame = Input.GetButton("Jump");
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
