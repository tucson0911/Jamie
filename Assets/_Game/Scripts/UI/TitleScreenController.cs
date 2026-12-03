using System.Collections;
using Jamie.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FMODUnity;

namespace Jamie
{
    [DisallowMultipleComponent]
    public sealed class TitleScreenController : MonoBehaviour
    {
        [Header("Start Game")]
        [SerializeField] private string firstPhaseScene = "Phase_1";
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.4f;
        [SerializeField] private CanvasGroup fadeOverlay;

        [Header("Menu")]
        [SerializeField] private CanvasGroup menuGroup;
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;

        [Header("Settings")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeLabel;
        [SerializeField] private StudioEventEmitter musicPlayer;

        private MasterVolumeSettings volumeSettings;
        private bool starting;

        private void Awake()
        {
            volumeSettings = MasterVolumeSettings.GetOrCreate();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            settingsPanel.SetActive(false);
            RefreshVolume();
        }

        private void Start() => Select(startButton.gameObject);

        private void Update()
        {
            if (!starting && settingsPanel.activeSelf &&
                Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseSettings();
        }

        public void OpenSettings()
        {
            if (starting)
                return;

            menuGroup.interactable = false;
            menuGroup.blocksRaycasts = false;
            RefreshVolume();
            settingsPanel.SetActive(true);
            Select(volumeSlider.gameObject);
        }

        public void CloseSettings()
        {
            volumeSettings.Save();
            settingsPanel.SetActive(false);
            menuGroup.interactable = true;
            menuGroup.blocksRaycasts = true;
            Select(settingsButton.gameObject);
        }

        public void SetMasterVolume(float value)
        {
            volumeSettings.SetVolume(value);
            UpdateVolumeLabel();
        }

        private void RefreshVolume()
        {
            volumeSlider.SetValueWithoutNotify(volumeSettings.Volume);
            UpdateVolumeLabel();
        }

        private void UpdateVolumeLabel() =>
            volumeLabel.text = Mathf.RoundToInt(volumeSettings.Volume * 100f) + "%";

        public void StartGame()
        {
            if (starting)
                return;

            if (!Application.CanStreamedLevelBeLoaded(firstPhaseScene))
            {
                Debug.LogError($"Add '{firstPhaseScene}' to the enabled Build Profiles scene list.", this);
                return;
            }

            starting = true;
            menuGroup.interactable = false;
            menuGroup.blocksRaycasts = false;
            settingsPanel.SetActive(false);
            fadeOverlay.blocksRaycasts = true;
            Select(null);
            volumeSettings.Save();
            StartCoroutine(StartNewGame());
        }

        private IEnumerator StartNewGame()
        {
            float elapsed = 0f;
            while (elapsed < fadeOutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Clamp01(elapsed / fadeOutSeconds);
                yield return null;
            }

            fadeOverlay.alpha = 1f;
            GameSession.ResetForNewGame();
            Time.timeScale = 1f;
            
            if (musicPlayer != null && musicPlayer.IsPlaying())
            {
                musicPlayer.EventInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                musicPlayer.Stop();
            }
            yield return SceneManager.LoadSceneAsync(firstPhaseScene, LoadSceneMode.Single);
        }

        public void QuitGame()
        {
            if (starting)
                return;

            volumeSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void Select(GameObject target)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(target);
        }

        private void OnDisable()
        {
            if (volumeSettings != null)
                volumeSettings.Save();
        }
    }
}
