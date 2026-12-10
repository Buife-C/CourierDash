using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A trigger zone at the entrance of the crate room. When the player walks in,
/// it wakes up the enemy. Put it on an object with a Box Collider (Is Trigger ticked).
/// </summary>
[RequireComponent(typeof(Collider))]
public class EnemyWakeTrigger : MonoBehaviour
{
    [SerializeField] private EnemyAI[] enemies;
    [SerializeField] private bool onlyOnce = true;

    [Tooltip("Extra things to happen, e.g. a dialogue line or a sound.")]
    public UnityEvent onTriggered;

    private bool done;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (done && onlyOnce) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;

        done = true;
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null) enemy.WakeUp();
        }
        onTriggered.Invoke();
    }
}
