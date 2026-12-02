using UnityEngine;
using UnityEngine.SceneManagement;

namespace Jamie
{
    [DisallowMultipleComponent]
    public sealed class MasterVolumeSettings : MonoBehaviour
    {
        private const string PreferenceKey = "Jamie.MasterVolume";
        private static MasterVolumeSettings instance;
        private bool applyFmodVolume = true;
        private bool changed;

        public float Volume { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() => GetOrCreate();

        public static MasterVolumeSettings GetOrCreate()
        {
            if (instance == null)
                new GameObject("Master Volume Settings").AddComponent<MasterVolumeSettings>();

            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(PreferenceKey, 1f));
            AudioListener.volume = Volume;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public void SetVolume(float volume)
        {
            Volume = Mathf.Clamp01(volume);
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat(PreferenceKey, Volume);
            changed = true;
            applyFmodVolume = true;
            ApplyFmodVolume();
        }

        private void Update()
        {
            if (applyFmodVolume)
                ApplyFmodVolume();
        }

        private void ApplyFmodVolume()
        {
            // Banks can finish loading after the menu or a phase has opened.
            if (!FMODUnity.RuntimeManager.IsInitialized)
                return;

            var system = FMODUnity.RuntimeManager.StudioSystem;
            if (system.getBus("bus:/", out var masterBus) == FMOD.RESULT.OK &&
                masterBus.setVolume(Volume) == FMOD.RESULT.OK)
                applyFmodVolume = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) =>
            applyFmodVolume = true;

        public void Save()
        {
            if (!changed)
                return;

            PlayerPrefs.Save();
            changed = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Save();
        }

        private void OnApplicationQuit() => Save();

        private void OnDestroy()
        {
            if (instance != this)
                return;

            SceneManager.sceneLoaded -= OnSceneLoaded;
            Save();
            instance = null;
        }
    }
}
