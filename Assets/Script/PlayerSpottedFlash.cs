using System.Collections;
using UnityEngine;

/// <summary>
/// Flashes the character red. Hook Flash() to the enemy's On Spotted event
/// so the player instantly knows they've been seen. Put it on Survivalist (1).
/// </summary>
public class PlayerSpottedFlash : MonoBehaviour
{
    [SerializeField] private Color flashColor = new Color(1f, 0.15f, 0.15f);
    [Tooltip("Length of one flash, in seconds.")]
    [SerializeField] private float flashDuration = 0.25f;
    [SerializeField] private int flashCount = 2;

    private Material[] materials;
    private Color[] originals;
    private string[] colorProps;
    private Coroutine running;

    private void Awake()
    {
        var list = new System.Collections.Generic.List<Material>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is SkinnedMeshRenderer || r is MeshRenderer)
                list.AddRange(r.materials);   // our own copies, so the asset isn't changed
        }

        materials = list.ToArray();
        originals = new Color[materials.Length];
        colorProps = new string[materials.Length];

        for (int i = 0; i < materials.Length; i++)
        {
            Material m = materials[i];
            colorProps[i] = m.HasProperty("_BaseColor") ? "_BaseColor"
                          : m.HasProperty("_Color") ? "_Color" : null;
            if (colorProps[i] != null) originals[i] = m.GetColor(colorProps[i]);
        }

        Debug.Log($"{name}: PlayerSpottedFlash found {materials.Length} materials to flash.");
    }

    [ContextMenu("Test Flash")]
    public void Flash()
    {
        if (running != null)
        {
            StopCoroutine(running);
            SetBlend(0f);
        }
        running = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        for (int n = 0; n < flashCount; n++)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / flashDuration;
                SetBlend(Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));   // 0 -> 1 -> 0
                yield return null;
            }
        }
        SetBlend(0f);
        running = null;
    }

    private void SetBlend(float amount)
    {
        for (int i = 0; i < materials.Length; i++)
        {
            if (colorProps[i] == null) continue;
            materials[i].SetColor(colorProps[i], Color.Lerp(originals[i], flashColor, amount));
        }
    }
}