using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Jamie.Gameplay;

public class NoteManager : MonoBehaviour
{
    public static NoteManager Instance;

    [Header("UI References")]
    [SerializeField] private GameObject noteCanvasPanel = null;
    [SerializeField] private TextMeshProUGUI titleTextField = null;
    [SerializeField] private TextMeshProUGUI bodyTextField = null;
    [SerializeField] private Button closeButton = null;
    [SerializeField] private Image noteUIImage = null;
    [SerializeField] private Image backgroundImage = null;

    private Sprite defaultBackgroundSprite;
    private Vector2 defaultImageSize;

    private float timeScaleBeforeReading = 1f;

    public bool IsOpen { get; private set; }
    public NoteItem CurrentNote { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (backgroundImage != null)
            defaultBackgroundSprite = backgroundImage.sprite;

        if (noteUIImage != null)
            defaultImageSize = noteUIImage.rectTransform.sizeDelta;
    }

    private void Start()
    {
        if (Instance != this)
            return;

        if (noteCanvasPanel != null)
            noteCanvasPanel.SetActive(false);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseNote);
    }

    public void OpenNote(NoteItem note)
    {
        if (Instance != this || note == null || IsOpen)
            return;

        if (noteCanvasPanel == null)
        {
            Debug.LogError("Assign Note Canvas Panel on NoteManager.", this);
            return;
        }

        CurrentNote = note;
        IsOpen = true;
        timeScaleBeforeReading = Time.timeScale;
        if (backgroundImage != null)
        {
            Sprite background = note.journalEntry != null ? note.journalEntry.BackgroundSprite : null;

            backgroundImage.sprite = background != null ? background : defaultBackgroundSprite;
        }

        if (titleTextField != null)
            titleTextField.text = note.ContentTitle;

        if (bodyTextField != null)
            bodyTextField.text = note.ContentBody;

        if (noteUIImage != null)
        {
            Sprite image = note.ContentImage;

            noteUIImage.gameObject.SetActive(image != null);

            if (image != null)
            {
                noteUIImage.sprite = image;

                Vector2 size = defaultImageSize;

                if (note.noteImageWidth > 0f)
                    size.x = note.noteImageWidth;

                if (note.noteImageHeight > 0f)
                    size.y = note.noteImageHeight;

                noteUIImage.rectTransform.sizeDelta = size;
            }
        }

        noteCanvasPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseNote()
    {
        if (Instance != this || !IsOpen)
            return;

        NoteItem finishedNote = CurrentNote;
        CurrentNote = null;
        IsOpen = false;

        if (noteCanvasPanel != null)
            noteCanvasPanel.SetActive(false);

        Time.timeScale = timeScaleBeforeReading;

        if (finishedNote != null)
        {
            GameSession.GetOrCreate()
                .AddJournalEntry(finishedNote.journalEntry);

            finishedNote.FinishReading();
        }
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(CloseNote);

        if (Instance == this)
        {
            if (IsOpen)
                Time.timeScale = timeScaleBeforeReading;

            Instance = null;
        }
    }
}
