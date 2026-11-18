using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A cooldown meter for the throw. The bar is empty right after a throw and
/// fills up as the cooldown recharges, so the player can see when they can
/// throw again. Put this on a UI Slider.
/// </summary>
[RequireComponent(typeof(Slider))]
public class ThrowCooldownUI : MonoBehaviour
{
    [SerializeField] private PlayerThrower thrower;

    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 1f;
    }

    private void Update()
    {
        if (thrower == null) return;
        slider.value = 1f - thrower.Cooldown01;
    }
}
