using UnityEngine;

public abstract class ProjectileBehaviour : ScriptableObject
{
    public abstract void Move(float velocity, float maxRange, LayerMask groundMask);
}
