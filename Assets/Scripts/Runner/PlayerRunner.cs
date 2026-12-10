using UnityEngine;

/// <summary>
/// Runs forward on its own along +Z and can't stop or leave the road. It can only jump.
/// If you give it an Animator, it sets the triggers "Run", "Jump" and "Die" and the bool "Dead"
/// (whichever the controller has).
/// </summary>
public class PlayerRunner : MonoBehaviour
{
    public float startSpeed = 7f;
    public float maxSpeed = 13f;
    [Tooltip("Speed gained per second while running.")]
    public float acceleration = 0.1f;
    public float jumpHeight = 2.6f;
    public float jumpDuration = 0.8f;
    public Animator animator;

    public float Speed { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsAirborne => _jumpT >= 0f;

    float _jumpT = -1f;

    public void ResetRunner()
    {
        transform.position = Vector3.zero;
        Speed = startSpeed;
        IsRunning = false;
        IsDead = false;
        _jumpT = -1f;
        if (HasParam("Dead")) animator.SetBool("Dead", false);
        if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
        {
            animator.Rebind(); // back to the starting pose (Idle) and normal face
            animator.Update(0f);
        }
    }

    public void StartRunning()
    {
        IsRunning = true;
        Trigger("Run");
    }

    public void Jump()
    {
        if (IsAirborne || IsDead) return;
        _jumpT = 0f;
        Trigger("Jump");
    }

    public void Die()
    {
        IsDead = true;
        IsRunning = false;
        Trigger("Die");
        if (HasParam("Dead")) animator.SetBool("Dead", true);
    }

    void Update()
    {
        if (!IsRunning) return;
        float dt = Time.deltaTime;
        Speed = Mathf.Min(maxSpeed, Speed + acceleration * dt);

        var p = transform.position;
        p.z += Speed * dt;
        p.x = 0f; // stays on the road
        p.y = 0f;
        if (IsAirborne)
        {
            _jumpT += dt / jumpDuration;
            if (_jumpT >= 1f) { _jumpT = -1f; Trigger("Run"); }
            else p.y = 4f * jumpHeight * _jumpT * (1f - _jumpT); // smooth arc
        }
        transform.position = p;
    }

    void Trigger(string name)
    {
        if (HasParam(name)) animator.SetTrigger(name);
    }

    bool HasParam(string name)
    {
        if (animator == null || animator.runtimeAnimatorController == null || !animator.isActiveAndEnabled) return false;
        foreach (var p in animator.parameters) if (p.name == name) return true;
        return false;
    }
}
