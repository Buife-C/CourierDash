using System;
using UnityEngine;

/// <summary>
/// A ScriptableObject that stores one shared float value. In the Courier game
/// it represents the PACKAGE INTEGRITY: how well the parcel has survived.
/// (The field keeps the name "currentHealth" because it is the same idea as health.)
///
/// Lab 5: currentHealth + Subtract().
/// Lab 8: also raises OnChanged every time the value changes, so UI and audio
/// can listen for it without the hazards knowing they exist.
///
/// Create the asset via: Assets > Create > Courier > Package Integrity (GameEventSO)
/// </summary>
[CreateAssetMenu(fileName = "PackageIntegrity", menuName = "Courier/Package Integrity (GameEventSO)")]
public class GameEventSO : ScriptableObject
{
    [Tooltip("How much of the package is still intact. Hits zero when it is destroyed.")]
    public float currentHealth = 100f;

    [Tooltip("The full value. Also what currentHealth resets to when the game starts.")]
    public float maxHealth = 100f;

    /// <summary>Raised every time the value changes. Passes the new value.</summary>
    public event Action<float> OnChanged;

    private void OnEnable()
    {
        // ScriptableObject values survive between Play sessions in the editor,
        // so start every run from full.
        if (maxHealth <= 0f) maxHealth = 100f;
        currentHealth = maxHealth;
    }

    private void OnValidate()
    {
        if (maxHealth <= 0f) maxHealth = 100f;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

    /// <summary>Lowers the value by 'amount' and never lets it drop below zero.</summary>
    public void Subtract(float amount)
    {
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        OnChanged?.Invoke(currentHealth);
    }
}