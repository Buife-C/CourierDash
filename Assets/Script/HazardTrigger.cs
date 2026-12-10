using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A trigger volume that damages the package when the player enters it.
/// Put this on a cube (or any object with a Collider). The collider is made
/// a trigger automatically when the component is added.
///
/// 1. Drag the PackageIntegrity asset into the "Integrity" slot.
/// 2. Set how much damage this zone does.
/// 3. Use the "On Player Hit" list in the Inspector to hook up anything
///    visible: UI text, a screen flash, a sound, a particle burst...
/// </summary>
[RequireComponent(typeof(Collider))]
public class HazardTrigger : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private GameEventSO integrity;
    [SerializeField] private float damage = 10f;
    [Tooltip("If ticked, a player who is in the air when entering (jumping over it) takes no damage.")]
    [SerializeField] private bool onlyIfGrounded = true;

    [Header("Reaction (wire this up in the Inspector)")]
    public UnityEvent onPlayerHit;

    private void Reset()
    {
        // Runs when the component is first added: make the collider a trigger.
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Only react to the player.
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        // Jumping over the hazard avoids the damage.
        if (onlyIfGrounded && !player.IsGrounded) return;

        if (integrity == null)
        {
            Debug.LogError($"{name}: No GameEventSO assigned to HazardTrigger.");
            return;
        }

        integrity.Subtract(damage);
        Debug.Log($"{name}: package integrity is now {integrity.currentHealth}");

        onPlayerHit.Invoke();
    }
}
