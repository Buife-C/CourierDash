using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lab 8: listens for the GameEventSO's OnChanged event, updates the UI slider's
/// fill, and plays a sound at the exact moment the event fires.
/// The slider shows currentHealth / maxHealth, so it starts full and shrinks
/// as the value drops.
///
/// Put this on a UI Slider (with an AudioSource on the same object).
/// </summary>
[RequireComponent(typeof(Slider))]
public class HealthSliderUI : MonoBehaviour
{
    [SerializeField] private GameEventSO integrity;

    [Header("Audio")]
    [Tooltip("Leave empty to use the AudioSource on this object.")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip changedSound;
    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;
    [Tooltip("A random pitch in this range is used each time, so the sound doesn't get repetitive.")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);

    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;

        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (integrity == null)
        {
            Debug.LogError($"{name}: No GameEventSO assigned to HealthSliderUI.");
            return;
        }

        if (integrity.maxHealth <= 0f)
            Debug.LogWarning($"{name}: {integrity.name} has Max Health of 0, so the bar will always look empty.");

        integrity.OnChanged += HandleChanged;
        Refresh();
    }

    private void Start()
    {
        // Refresh again once everything else has finished starting up, in case
        // the asset was reset after this object was enabled.
        if (integrity != null) Refresh();
    }

    private void OnDisable()
    {
        if (integrity != null) integrity.OnChanged -= HandleChanged;
    }

    private void HandleChanged(float newValue)
    {
        Refresh();

        if (audioSource != null && changedSound != null)
        {
            audioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
            audioSource.PlayOneShot(changedSound, volume);
        }
    }

    private void Refresh()
    {
        slider.value = integrity.maxHealth > 0f
            ? Mathf.Clamp01(integrity.currentHealth / integrity.maxHealth)
            : 0f;
    }
}