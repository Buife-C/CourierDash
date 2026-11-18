using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Core interaction mechanic. Every frame it checks a sphere in front of the
/// player (Physics.OverlapSphereNonAlloc) for objects on the chosen layers,
/// picks the closest valid Interactable the player is facing, shows a prompt,
/// and triggers it when the Interact action is performed.
///
/// OnDrawGizmos draws the detection sphere in the Scene view (and in the Game
/// view if Gizmos is switched on): yellow when nothing is in range, green with
/// a line to the target when something is.
///
/// Put this on the same object as PlayerController.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string interactActionName = "Interact";

    [Header("Detection")]
    [Tooltip("Only objects on these layers can be interacted with.")]
    [SerializeField] private LayerMask interactableLayers;
    [Tooltip("Size of the detection sphere.")]
    [SerializeField] private float radius = 1.2f;
    [Tooltip("How far in front of the player the sphere sits.")]
    [SerializeField] private float forwardOffset = 1.0f;
    [Tooltip("How high above the feet the sphere sits.")]
    [SerializeField] private float heightOffset = 1.0f;
    [Range(-1f, 1f)]
    [Tooltip("How much the player must face the target. 1 = dead ahead, 0 = side on, -1 = anywhere.")]
    [SerializeField] private float minFacing = 0.2f;

    [Header("Prompt (optional)")]
    [SerializeField] private TMP_Text promptText;
    [Tooltip("{0} is replaced by the target's prompt. Change 'Hold' to 'Press' if you remove the Hold interaction.")]
    [SerializeField] private string promptFormat = "Hold E: {0}";

    /// <summary>The interactable currently in range, or null.</summary>
    public Interactable CurrentTarget { get; private set; }

    private InputAction interactAction;
    private readonly Collider[] hits = new Collider[16];

    private Vector3 DetectionCenter =>
        transform.position + Vector3.up * heightOffset + transform.forward * forwardOffset;

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError($"{name}: No InputActionAsset assigned to PlayerInteractor.");
            return;
        }

        var map = inputActions.FindActionMap(actionMapName, throwIfNotFound: false);
        interactAction = map?.FindAction(interactActionName, throwIfNotFound: false);

        if (interactAction == null)
            Debug.LogError($"{name}: Action \"{interactActionName}\" not found in map \"{actionMapName}\".");

        if (interactableLayers.value == 0)
            Debug.LogWarning($"{name}: Interactable Layers is set to Nothing, so nothing can be detected.");
    }

    private void OnEnable()
    {
        interactAction?.Enable();
    }

    private void OnDisable()
    {
        interactAction?.Disable();
    }

    private void Update()
    {
        CurrentTarget = FindBestTarget();

        if (promptText != null)
            promptText.text = CurrentTarget != null ? string.Format(promptFormat, CurrentTarget.Prompt) : "";

        if (CurrentTarget != null && interactAction != null && interactAction.WasPerformedThisFrame())
            CurrentTarget.Interact();
    }

    private Interactable FindBestTarget()
    {
        int count = Physics.OverlapSphereNonAlloc(
            DetectionCenter, radius, hits, interactableLayers, QueryTriggerInteraction.Collide);

        Interactable best = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Interactable candidate = hits[i].GetComponentInParent<Interactable>();
            if (candidate == null || !candidate.CanInteract) continue;

            // Flat direction from the player to the target.
            Vector3 toTarget = hits[i].bounds.center - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.sqrMagnitude;

            // Ignore targets the player isn't facing.
            if (distance > 0.0001f && Vector3.Dot(transform.forward, toTarget.normalized) < minFacing)
                continue;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return best;
    }

    private void OnDrawGizmos()
    {
        bool hasTarget = Application.isPlaying && CurrentTarget != null;

        Gizmos.color = hasTarget ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(DetectionCenter, radius);

        if (hasTarget)
        {
            Vector3 chest = transform.position + Vector3.up * heightOffset;
            Gizmos.DrawLine(chest, CurrentTarget.transform.position);
        }
    }
}