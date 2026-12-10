using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The starting-room flow: an on-screen objective, and a note attached to the
/// parcel that the player reads with R.
///
///  Start               -> objective: find the parcel
///  ParcelPickedUp()    -> objective: press R to read the note
///  R                   -> the note opens (game paused), R or Esc closes it
///  note closed         -> objective: load up on bottles
///  BottlesCollected()  -> objective: head to the dead drop
///
/// SetObjective(text) can also be called from any UnityEvent (e.g. a trigger zone).
/// Put it on an empty object (e.g. MissionNote) in the scene.
/// </summary>
public class MissionNote : MonoBehaviour
{
    [Header("Objective (always-on prompt)")]
    [SerializeField] private TMP_Text objectiveText;
    [Tooltip("The dark box behind the objective text. Hidden when there's no objective.")]
    [SerializeField] private GameObject objectiveBackground;

    [Header("Note")]
    [Tooltip("The letter panel. Starts hidden.")]
    [SerializeField] private GameObject notePanel;

    [Header("Scripts to pause while the note is open")]
    [Tooltip("e.g. PlayerController, PlayerThrower, PlayerInteractor")]
    [SerializeField] private Behaviour[] pauseWhileReading;

    [Header("Objective text")]
    [SerializeField] private string findParcel = "Find the gold parcel.";
    [SerializeField] private string readNote = "A note is attached to the parcel. Press R to read it.";
    [SerializeField] private string loadBottles = "Load up on bottles. Hold E on the bottle pile.";
    [SerializeField] private string headOut = "Head to the dead drop. Stay out of sight.";

    public bool IsReading { get; private set; }

    private bool noteAvailable;
    private bool noteRead;
    private bool bottlesCollected;
    private CursorLockMode previousLock;
    private bool previousVisible;

    private void Start()
    {
        if (notePanel != null) notePanel.SetActive(false);
        SetObjective(findParcel);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (IsReading)
        {
            if (keyboard.rKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame) CloseNote();
        }
        else if (noteAvailable && keyboard.rKey.wasPressedThisFrame)
        {
            OpenNote();
        }
    }

    // ---------- Called from UnityEvents ----------

    /// <summary>Hook to the Parcel's On Interact.</summary>
    public void ParcelPickedUp()
    {
        noteAvailable = true;
        if (!noteRead) SetObjective(readNote);
    }

    /// <summary>Hook to the bottle pile's On Interact.</summary>
    public void BottlesCollected()
    {
        bottlesCollected = true;
        if (noteRead) SetObjective(headOut);
    }

    /// <summary>Show any objective text. Pass an empty string to hide it.</summary>
    public void SetObjective(string text)
    {
        bool show = !string.IsNullOrEmpty(text);
        if (objectiveText != null)
        {
            objectiveText.text = text;
            objectiveText.gameObject.SetActive(show);
        }
        if (objectiveBackground != null) objectiveBackground.SetActive(show);
    }

    /// <summary>Hook to a Close button on the note, if you add one.</summary>
    public void CloseNote()
    {
        if (!IsReading) return;
        IsReading = false;

        if (notePanel != null) notePanel.SetActive(false);
        SetPaused(false);

        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;

        if (!noteRead)
        {
            noteRead = true;
            SetObjective(bottlesCollected ? headOut : loadBottles);
        }
    }

    // ---------- Internals ----------

    private void OpenNote()
    {
        IsReading = true;

        if (notePanel != null) notePanel.SetActive(true);
        SetPaused(true);

        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void SetPaused(bool paused)
    {
        Time.timeScale = paused ? 0f : 1f;
        foreach (Behaviour b in pauseWhileReading)
        {
            if (b != null) b.enabled = !paused;
        }
    }
}
