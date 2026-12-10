using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows how close the enemy is to detecting the player, using a UI Slider.
/// Fades in when the enemy starts noticing, pops when it starts filling,
/// pops bigger and flashes red when the player is fully detected.
/// Put it on the Slider object.
/// </summary>
public class DetectionMeterUI : MonoBehaviour
{
    [SerializeField] private EnemyAI enemy;
    [SerializeField] private Slider slider;
    [Tooltip("The slider's Fill image (Fill Area > Fill).")]
    [SerializeField] private Image fill;
    [Tooltip("Optional: a Canvas Group on this object so the meter can fade in and out.")]
    [SerializeField] private CanvasGroup group;

    [Header("Look")]
    [SerializeField] private Color lowColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color highColor = new Color(1f, 0.1f, 0.1f);
    [SerializeField] private float fadeSpeed = 4f;
    [SerializeField] private float popScale = 1.2f;
    [SerializeField] private float popSettleSpeed = 4f;
    [SerializeField] private float flashSpeed = 12f;

    private Vector3 baseScale;
    private float pop;
    private float lastValue;
    private bool wasFull;

    private void Awake()
    {
        if (slider == null) slider = GetComponent<Slider>();
        if (group == null) group = GetComponent<CanvasGroup>();
        if (enemy == null) enemy = FindAnyObjectByType<EnemyAI>();

        baseScale = transform.localScale;

        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.interactable = false;
            slider.value = 0f;
        }
        if (group != null) group.alpha = 0f;
    }

    private void Update()
    {
        if (enemy == null || slider == null) return;

        bool chasing = enemy.State == EnemyState.Chase || enemy.State == EnemyState.Catch;
        float value = chasing ? 1f : enemy.Detection01;
        slider.value = value;

        // Pop when it starts filling, and a bigger pop when it fills up.
        if (lastValue <= 0.01f && value > 0.01f) pop = 1f;
        bool full = value >= 0.999f;
        if (full && !wasFull) pop = 1.6f;
        wasFull = full;
        lastValue = value;

        pop = Mathf.MoveTowards(pop, 0f, popSettleSpeed * Time.deltaTime);
        transform.localScale = baseScale * (1f + (popScale - 1f) * pop);

        // Colour: yellow -> red, flashing when fully detected.
        if (fill != null)
        {
            Color c = Color.Lerp(lowColor, highColor, value);
            if (full) c = Color.Lerp(highColor, Color.white, (Mathf.Sin(Time.time * flashSpeed) + 1f) * 0.3f);
            fill.color = c;
        }

        // Only show the meter while the enemy is noticing something.
        if (group != null)
        {
            float target = value > 0.01f ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
        }
    }
}
