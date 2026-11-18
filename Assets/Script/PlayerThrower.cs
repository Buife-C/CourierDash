using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// The hero mechanic: throw a noise-making object to lure attention away.
/// Reads the Attack action (left mouse / gamepad), throws in the direction the
/// camera is looking with a little upward angle, and counts ammo.
/// Every number lives in a ThrowableSO, so it can be tuned (or swapped for a
/// different throwable) without editing code.
///
/// Put this on the player, next to PlayerController.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerThrower : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private ThrowableSO throwable;

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string throwActionName = "Attack";

    [Header("Spawn")]
    [Tooltip("Optional. An empty child object at chest height where throws start.")]
    [SerializeField] private Transform throwOrigin;

    [Header("UI (optional)")]
    [SerializeField] private TMP_Text ammoText;

    [Header("Events (camera shake, extra sounds...)")]
    public UnityEvent onThrow;
    public UnityEvent onOutOfAmmo;

    public int Ammo { get; private set; }

    /// <summary>1 right after a throw, falling to 0 when the next throw is ready.</summary>
    public float Cooldown01 =>
        (throwable != null && throwable.cooldown > 0f)
            ? Mathf.Clamp01((nextThrowTime - Time.time) / throwable.cooldown)
            : 0f;

    private CharacterController controller;
    private Transform cameraTransform;
    private InputAction throwAction;
    private float nextThrowTime;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (Camera.main != null) cameraTransform = Camera.main.transform;

        if (throwable == null)
        {
            Debug.LogError($"{name}: No ThrowableSO assigned to PlayerThrower.");
            return;
        }

        Ammo = throwable.startingAmmo;
        UpdateUI();

        if (inputActions == null)
        {
            Debug.LogError($"{name}: No InputActionAsset assigned to PlayerThrower.");
            return;
        }

        var map = inputActions.FindActionMap(actionMapName, throwIfNotFound: false);
        throwAction = map?.FindAction(throwActionName, throwIfNotFound: false);

        if (throwAction == null)
            Debug.LogError($"{name}: Action \"{throwActionName}\" not found in map \"{actionMapName}\".");
    }

    private void OnEnable()
    {
        throwAction?.Enable();
    }

    private void OnDisable()
    {
        throwAction?.Disable();
    }

    private void Update()
    {
        if (throwable == null || throwAction == null) return;

        if (throwAction.WasPressedThisFrame()) TryThrow();
    }

    /// <summary>Call this from an Interactable's On Interact list to pick up more.</summary>
    public void AddAmmo(int amount)
    {
        if (throwable == null) return;
        Ammo = Mathf.Min(Ammo + amount, throwable.maxAmmo);
        UpdateUI();
    }

    private void TryThrow()
    {
        if (Time.time < nextThrowTime) return;

        if (Ammo <= 0)
        {
            onOutOfAmmo.Invoke();
            return;
        }

        if (throwable.projectilePrefab == null)
        {
            Debug.LogError($"{throwable.name}: No projectile prefab assigned.");
            return;
        }

        Throw();
    }

    private void Throw()
    {
        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
        if (flat.sqrMagnitude < 0.001f) flat = transform.forward;

        // Aim along the camera's direction, tilted upward by a fixed angle.
        Vector3 right = Vector3.Cross(Vector3.up, flat);
        Vector3 direction = Quaternion.AngleAxis(-throwable.upwardAngle, right) * flat;

        // Face the throw.
        transform.rotation = Quaternion.LookRotation(flat);

        Vector3 origin = throwOrigin != null
            ? throwOrigin.position
            : transform.position + Vector3.up * 1.4f + flat * 0.5f;

        GameObject thrown = Instantiate(throwable.projectilePrefab, origin, Quaternion.identity);

        // Don't let the throw collide with the thrower.
        if (thrown.TryGetComponent(out Collider thrownCollider))
            Physics.IgnoreCollision(thrownCollider, controller);

        if (thrown.TryGetComponent(out Rigidbody body))
            body.linearVelocity = direction * throwable.throwSpeed;

        if (thrown.TryGetComponent(out NoiseProjectile projectile))
            projectile.Init(throwable);
        else
            Debug.LogWarning($"{thrown.name}: The projectile prefab has no NoiseProjectile script.");

        AudioUtility.PlayVaried(
            throwable.throwSound, origin, 1f, throwable.pitchRange, throwable.volumeRange);

        Ammo--;
        nextThrowTime = Time.time + throwable.cooldown;
        UpdateUI();
        onThrow.Invoke();
    }

    private void UpdateUI()
    {
        if (ammoText != null && throwable != null)
            ammoText.text = $"{throwable.displayName}: {Ammo}";
    }
}