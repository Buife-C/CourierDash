using System.Collections;
using UnityEngine;

/// <summary>
/// Lab 7: drives the "_FlashAmount" float of the HitFlash Shader Graph.
/// Call Flash() (for example from an Interactable's On Interact list, or a
/// NoiseListener's On Heard list) and the object flashes up to full colour and
/// smoothly fades back.
///
/// Optionally, assign a GameEventSO to "Flash When Changed" and the object
/// flashes automatically every time that value changes (for example when the
/// parcel's integrity drops).
///
/// Put this on an object whose material uses the HitFlash shader.
/// </summary>
public class FlashOnInteract : MonoBehaviour
{
    [Tooltip("Leave empty to use the first Renderer on this object or its children.")]
    [SerializeField] private Renderer targetRenderer;

    [Header("Timing (seconds)")]
    [SerializeField] private float flashInTime = 0.05f;
    [SerializeField] private float flashOutTime = 0.4f;

    [Header("Strength")]
    [Range(0f, 1f)]
    [SerializeField] private float peakAmount = 1f;

    [Header("Auto flash (optional)")]
    [Tooltip("If set, this object flashes every time this value changes.")]
    [SerializeField] private GameEventSO flashWhenChanged;

    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

    private Material material;
    private Coroutine routine;

    private void Awake()
    {
        if (targetRenderer == null) targetRenderer = GetComponentInChildren<Renderer>();

        if (targetRenderer == null)
        {
            Debug.LogError($"{name}: No Renderer found for FlashOnInteract.");
            return;
        }

        // Accessing .material creates a private copy, so only this object flashes.
        material = targetRenderer.material;

        if (!material.HasProperty(FlashAmountId))
            Debug.LogWarning($"{name}: Material has no \"_FlashAmount\" property. Is it using the HitFlash shader?");
    }

    private void OnEnable()
    {
        if (flashWhenChanged != null) flashWhenChanged.OnChanged += HandleChanged;
    }

    private void OnDisable()
    {
        if (flashWhenChanged != null) flashWhenChanged.OnChanged -= HandleChanged;
    }

    private void HandleChanged(float newValue)
    {
        Flash();
    }

    /// <summary>Starts the flash. Safe to call repeatedly.</summary>
    public void Flash()
    {
        if (material == null) return;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        // Ramp up quickly.
        float t = 0f;
        while (t < flashInTime)
        {
            t += Time.deltaTime;
            float k = flashInTime > 0f ? Mathf.Clamp01(t / flashInTime) : 1f;
            material.SetFloat(FlashAmountId, Mathf.Lerp(0f, peakAmount, k));
            yield return null;
        }

        // Fade back out smoothly.
        t = 0f;
        while (t < flashOutTime)
        {
            t += Time.deltaTime;
            float k = flashOutTime > 0f ? Mathf.Clamp01(t / flashOutTime) : 1f;
            material.SetFloat(FlashAmountId, Mathf.Lerp(peakAmount, 0f, Mathf.SmoothStep(0f, 1f, k)));
            yield return null;
        }

        material.SetFloat(FlashAmountId, 0f);
        routine = null;
    }
}