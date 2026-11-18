using UnityEngine;

/// <summary>
/// Plays a random clip from a list with a random pitch and volume each time,
/// and never the same clip twice in a row. Call Play() from any UnityEvent
/// (a watcher's On Heard, a hazard's On Spotted, a pickup's On Interact...).
/// Needs an AudioSource on the same object.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class VariedAudio : MonoBehaviour
{
    [SerializeField] private AudioClip[] clips;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.9f, 1.1f);
    [SerializeField] private Vector2 volumeRange = new Vector2(0.8f, 1f);

    private AudioSource source;
    private int lastIndex = -1;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
    }

    public void Play()
    {
        if (clips == null || clips.Length == 0) return;

        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1)
        {
            while (index == lastIndex) index = Random.Range(0, clips.Length);
        }
        lastIndex = index;

        if (clips[index] == null) return;

        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(clips[index], Random.Range(volumeRange.x, volumeRange.y));
    }
}
