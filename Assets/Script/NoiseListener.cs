using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Anything that can hear a noise: a watcher now, the enemy AI later.
/// It needs a Collider and must be on the NoiseListener layer.
///
/// When a noise reaches it, it turns to face the noise, runs the On Heard
/// events (wire up a flash, a sound...), stays alert for a while, then settles
/// back to its original facing.
/// </summary>
public class NoiseListener : MonoBehaviour
{
    [Header("Behaviour")]
    [SerializeField] private bool turnToFaceNoise = true;
    [SerializeField] private float turnSpeed = 6f;
    [Tooltip("How long it stays distracted after hearing something.")]
    [SerializeField] private float alertDuration = 4f;

    [Header("Events (wire these up in the Inspector)")]
    public UnityEvent onHeard;
    public UnityEvent onCalmDown;

    /// <summary>Code can subscribe to this too (the AI will use it in Milestone 3).</summary>
    public event Action<Vector3> Heard;

    public bool IsAlert { get; private set; }
    public Vector3 LastHeardPosition { get; private set; }

    private Quaternion homeRotation;
    private float alertTimer;
    private float lastHeardTime = -10f;

    private void Awake()
    {
        homeRotation = transform.rotation;
    }

    /// <summary>Called by NoiseEmitter. Returns true if the noise was registered.</summary>
    public bool Hear(Vector3 position)
    {
        // Several colliders on the same object shouldn't register one noise twice.
        if (Time.time - lastHeardTime < 0.05f) return false;
        lastHeardTime = Time.time;

        LastHeardPosition = position;
        IsAlert = true;
        alertTimer = alertDuration;

        onHeard.Invoke();
        Heard?.Invoke(position);
        return true;
    }

    private void Update()
    {
        if (!turnToFaceNoise && !IsAlert) return;

        if (IsAlert)
        {
            Vector3 toNoise = LastHeardPosition - transform.position;
            toNoise.y = 0f;

            if (turnToFaceNoise && toNoise.sqrMagnitude > 0.01f)
                RotateToward(Quaternion.LookRotation(toNoise));

            alertTimer -= Time.deltaTime;
            if (alertTimer <= 0f)
            {
                IsAlert = false;
                onCalmDown.Invoke();
            }
        }
        else if (turnToFaceNoise)
        {
            RotateToward(homeRotation);
        }
    }

    private void RotateToward(Quaternion target)
    {
        transform.rotation = Quaternion.Slerp(
            transform.rotation, target, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
    }
}
