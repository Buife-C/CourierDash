using UnityEngine;

/// <summary>
/// Put this on the thrown object's prefab (next to a Rigidbody and a Collider).
/// When it lands it plays its sound, spawns its effect, makes a noise that
/// nearby NoiseListeners hear, and removes itself. All numbers come from the
/// ThrowableSO that PlayerThrower hands it.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class NoiseProjectile : MonoBehaviour
{
    private ThrowableSO data;
    private bool landed;

    public void Init(ThrowableSO throwable)
    {
        data = throwable;
        Destroy(gameObject, data.lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (landed || data == null) return;
        if (collision.relativeVelocity.magnitude < data.minImpactSpeed) return;

        landed = true;

        if (data.impactEffect != null)
            Destroy(Instantiate(data.impactEffect, transform.position, Quaternion.identity), 3f);

        AudioUtility.PlayVaried(
            data.impactSound, transform.position, data.impactVolume, data.pitchRange, data.volumeRange);

        NoiseEmitter.Emit(transform.position, data.noiseRadius, data.listenerLayers);

        Destroy(gameObject);
    }

    private void OnDrawGizmos()
    {
        // Shows how far the landing noise would carry, handy while tuning.
        if (data == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, data.noiseRadius);
    }
}