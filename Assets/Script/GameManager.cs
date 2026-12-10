using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Lab 11: basic Win / Loss handling for Courier Dash.
// Win  -> call Win() (e.g. from the DeadDrop's On Interact event).
// Loss -> call LoseCaught() (e.g. from EnemyAI's caught event),
//         or automatically when PackageIntegrity reaches zero.
public class GameManager : MonoBehaviour
{
    [Header("Integrity (you lose when it reaches zero)")]
    [SerializeField] private GameEventSO integrity;

    [Header("End screen UI")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitle;
    [SerializeField] private TMP_Text endMessage;

    [Header("Text")]
    [SerializeField] private string winTitle = "Delivered";
    [TextArea] [SerializeField] private string winMessage = "The parcel reached the dead drop.";
    [SerializeField] private string loseTitle = "Mission Failed";
    [TextArea] [SerializeField] private string caughtMessage = "You were caught.";
    [TextArea] [SerializeField] private string brokenMessage = "The parcel was destroyed.";

    [Header("Scripts to switch off when the game ends")]
    [Tooltip("e.g. PlayerController, PlayerThrower, PlayerInteractor, EnemyAI")]
    [SerializeField] private Behaviour[] disableOnEnd;

    [Header("Audio (optional)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    public bool IsOver { get; private set; }

    private void Start()
    {
        Time.timeScale = 1f;
        if (endPanel != null) endPanel.SetActive(false);
    }

    private void Update()
    {
        // Loss condition 1: package integrity hits zero.
        if (!IsOver && integrity != null && integrity.currentHealth <= 0f)
        {
            End(loseTitle, brokenMessage, loseClip);
        }
    }

    // Hook these up in the Inspector (UnityEvents).
    public void Win()        => End(winTitle, winMessage, winClip);
    public void LoseCaught() => End(loseTitle, caughtMessage, loseClip);
    public void LoseBroken() => End(loseTitle, brokenMessage, loseClip);

    private void End(string title, string message, AudioClip clip)
    {
        if (IsOver) return;          // only end once
        IsOver = true;

        foreach (Behaviour b in disableOnEnd)
        {
            if (b != null) b.enabled = false;
        }

        if (endPanel != null) endPanel.SetActive(true);
        if (endTitle != null) endTitle.text = title;
        if (endMessage != null) endMessage.text = message;

        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);

        Time.timeScale = 0f;         // freeze the game
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;       // so the Restart button can be clicked
    }

    // Hook this to the Restart button's On Click.
    public void Restart()
    {
        Time.timeScale = 1f;

        // ScriptableObject values survive a scene reload, so refill integrity first.
        if (integrity != null) integrity.currentHealth = integrity.maxHealth;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
