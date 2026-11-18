using UnityEngine;

/// <summary>
/// Makes a noise at a position. Everything with a NoiseListener within the
/// radius (on the given layers) hears it. Used by thrown objects now, and
/// reusable later for footsteps, glass, doors and so on.
/// </summary>
public static class NoiseEmitter
{
    private static readonly Collider[] buffer = new Collider[32];

    /// <summary>Returns how many listeners heard the noise.</summary>
    public static int Emit(Vector3 position, float radius, LayerMask listenerLayers)
    {
        int count = Physics.OverlapSphereNonAlloc(
            position, radius, buffer, listenerLayers, QueryTriggerInteraction.Collide);

        int heard = 0;
        for (int i = 0; i < count; i++)
        {
            NoiseListener listener = buffer[i].GetComponentInParent<NoiseListener>();
            if (listener == null) continue;

            if (listener.Hear(position)) heard++;
        }

        return heard;
    }
}
