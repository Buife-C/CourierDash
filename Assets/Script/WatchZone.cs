using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The area a watcher can see. While the watcher is NOT distracted, a player
/// standing in the zone gets spotted and the package takes damage. Lure the
/// watcher's attention away (throw something) and the zone becomes safe.
///
/// Put this on an object with a Box Collider (made a trigger automatically)
/// placed in front of the watcher.
/// </summary>
[RequireComponent(typeof(Collider))]
public class WatchZone : MonoBehaviour
{
    [SerializeField] private NoiseListener watcher;
    [SerializeField] private GameEventSO integrity;
    [SerializeField] private float damage = 10f;
    [Tooltip("Seconds between hits while the player stays in view.")]
    [SerializeField] private float hitCooldown = 1.5f;
    [Tooltip("If ticked, a crouching player is not spotted.")]
    [SerializeField] private bool crouchHides = false;

    [Header("Events (alarm sound, flash...)")]
    public UnityEvent onSpotted;

    private float nextHitTime;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (watcher == null || integrity == null) return;
        if (watcher.IsAlert) return;                 // distracted: safe to pass
        if (Time.time < nextHitTime) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;
        if (crouchHides && player.IsCrouching) return;

        nextHitTime = Time.time + hitCooldown;
        integrity.Subtract(damage);
        onSpotted.Invoke();
    }
}
