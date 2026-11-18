using UnityEngine;

/// <summary>
/// All the numbers and assets for one kind of throwable (bottle, tin can, brick...).
/// Designers can create new ones and tweak them in the Inspector without
/// touching any C#.
/// Create via: Assets > Create > Courier > Throwable
/// </summary>
[CreateAssetMenu(fileName = "NewThrowable", menuName = "Courier/Throwable")]
public class ThrowableSO : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Bottle";

    [Header("Prefabs and effects")]
    [Tooltip("The thing that flies. Needs a Rigidbody, a Collider and the NoiseProjectile script.")]
    public GameObject projectilePrefab;
    [Tooltip("Particle burst spawned where it lands (optional).")]
    public GameObject impactEffect;
    public AudioClip throwSound;
    public AudioClip impactSound;
    [Range(0f, 1f)] public float impactVolume = 1f;

    [Header("Sound variation (stops repeated sounds getting tiring)")]
    [Tooltip("Each throw and impact plays at a random pitch between these two values.")]
    public Vector2 pitchRange = new Vector2(0.9f, 1.1f);
    [Tooltip("Each throw and impact is scaled by a random volume between these two values.")]
    public Vector2 volumeRange = new Vector2(0.8f, 1f);

    [Header("Throw")]
    [Tooltip("Launch speed in metres per second.")]
    public float throwSpeed = 12f;
    [Range(0f, 60f)]
    [Tooltip("How far above level the throw is aimed, in degrees.")]
    public float upwardAngle = 20f;
    [Tooltip("Seconds between throws.")]
    public float cooldown = 0.6f;
    [Tooltip("Seconds before an unused projectile is cleaned up.")]
    public float lifetime = 8f;

    [Header("Ammo")]
    public int startingAmmo = 3;
    public int maxAmmo = 5;

    [Header("Noise")]
    [Tooltip("How far the landing noise carries, in metres.")]
    public float noiseRadius = 12f;
    [Tooltip("Which layers contain things that can hear (set this to NoiseListener).")]
    public LayerMask listenerLayers;
    [Tooltip("Ignore bumps slower than this, so it doesn't 'land' at the moment it is thrown.")]
    public float minImpactSpeed = 1f;
}