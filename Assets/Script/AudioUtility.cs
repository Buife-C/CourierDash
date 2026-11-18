using UnityEngine;

/// <summary>
/// Small helper for sounds that should never sound identical twice.
/// Plays a clip at a position with a random pitch and volume.
/// </summary>
public static class AudioUtility
{
    public static void PlayVaried(
        AudioClip clip, Vector3 position, float volume, Vector2 pitchRange, Vector2 volumeRange)
    {
        if (clip == null) return;

        var temp = new GameObject($"OneShot_{clip.name}");
        temp.transform.position = position;

        var source = temp.AddComponent<AudioSource>();
        source.clip = clip;
        source.spatialBlend = 1f;   // 3D, so distance matters
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.volume = volume * Random.Range(volumeRange.x, volumeRange.y);
        source.Play();

        Object.Destroy(temp, clip.length / Mathf.Max(0.1f, source.pitch) + 0.1f);
    }
}
