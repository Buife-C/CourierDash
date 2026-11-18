using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Put this on anything the courier can interact with: a doorbell, a mailbox,
/// a parcel pickup. The object also needs a Collider and must be on the
/// "Interactable" layer so the player's interactor can find it.
///
/// Use the "On Interact" list in the Inspector to hook up what happens:
/// show text, open a door, play a sound, spawn particles...
/// </summary>
public class Interactable : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Shown to the player as 'Press E: <prompt>'.")]
    [SerializeField] private string prompt = "Ring doorbell";
    [Tooltip("If ticked, this can only be used once.")]
    [SerializeField] private bool singleUse = true;

    [Header("Reaction (wire this up in the Inspector)")]
    public UnityEvent onInteract;

    public string Prompt => prompt;
    public bool CanInteract => !used;

    private bool used;

    public void Interact()
    {
        if (!CanInteract) return;

        onInteract.Invoke();

        if (singleUse) used = true;
    }
}
