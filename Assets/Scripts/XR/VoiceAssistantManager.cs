using System;
using System.Collections;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace ElectroLab.XR
{
    public enum NarrationType
    {
        None,
        LabIntroduction,
        DiodeExperiment,
        RLCExperiment
    }

    /// <summary>
    /// Central voice-guidance manager for ElectroLab VR.
    /// Provides reliable, headset-friendly 2D audio playback for instructor voice recordings,
    /// coordinates temporary locomotion pausing during introduction, and synchronizes workstation
    /// guidance with laboratory chair seating state.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class VoiceAssistantManager : MonoBehaviour
    {
        private static VoiceAssistantManager instance;
        public static VoiceAssistantManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = UnityEngine.Object.FindFirstObjectByType<VoiceAssistantManager>();
                }
                return instance;
            }
            private set => instance = value;
        }

        [Header("Audio Output")]
        [SerializeField] private AudioSource audioSource;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip clipLabIntroduction;
        [SerializeField] private AudioClip clipDiodeExperiment;
        [SerializeField] private AudioClip clipRLCExperiment;

        [Header("Volume Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float narrationVolume = 1.0f;

        // Current state tracking
        private NarrationType currentNarration = NarrationType.None;
        private Coroutine narrationCoroutine = null;
        private bool hasPlayedLabIntro = false;
        private bool isLocomotionPausedForIntro = false;
        private bool isDiodeOperationAllowed = false;
        private bool isRLCOperationAllowed = false;

        // Locomotion components cache
        private XROrigin cachedXROrigin;
        private Transform cachedLocomotionRoot;
        private DynamicMoveProvider cachedMoveProvider;
        private TeleportationProvider cachedTeleportProvider;
        private SnapTurnProvider cachedSnapTurnProvider;
        private ContinuousTurnProvider cachedContinuousTurnProvider;

        // Public Events
        public event Action<NarrationType> OnNarrationStarted;
        public event Action<NarrationType> OnNarrationCompleted;
        public event Action<NarrationType> OnNarrationCancelled;
        public event Action OnDiodeOperationAllowed;
        public event Action OnRLCOperationAllowed;

        // Public Properties
        public NarrationType CurrentNarration => currentNarration;
        public bool IsPlaying => audioSource != null && audioSource.isPlaying;
        public bool HasPlayedLabIntro => hasPlayedLabIntro;
        public bool IsLocomotionPausedForIntro => isLocomotionPausedForIntro;
        public bool IsDiodeOperationAllowed => isDiodeOperationAllowed;
        public bool IsRLCOperationAllowed => isRLCOperationAllowed;
        public AudioSource Source => audioSource;

        public AudioClip ClipLabIntroduction
        {
            get => clipLabIntroduction;
            set => clipLabIntroduction = value;
        }

        public AudioClip ClipDiodeExperiment
        {
            get => clipDiodeExperiment;
            set => clipDiodeExperiment = value;
        }

        public AudioClip ClipRLCExperiment
        {
            get => clipRLCExperiment;
            set => clipRLCExperiment = value;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            }

            InitializeAudioSource();
            LoadClipsIfNull();
            PreloadAudioClips();
            FindLocomotionComponents();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
                instance = null;
            }
        }

        private void Start()
        {
            VerifyAudioListenerAndDriver();
            hasPlayedLabIntro = false;
            isLocomotionPausedForIntro = false;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            // Reset cached references from previous scenes
            cachedXROrigin = null;
            cachedLocomotionRoot = null;
            cachedMoveProvider = null;
            cachedTeleportProvider = null;
            cachedSnapTurnProvider = null;
            cachedContinuousTurnProvider = null;

            FindLocomotionComponents();
            VerifyAudioListenerAndDriver();

            // Whenever a fresh laboratory session loads, reset introduction state and operation gates
            if (scene.name == "ElectroLab_Main")
            {
                hasPlayedLabIntro = false;
                isLocomotionPausedForIntro = false;
                isDiodeOperationAllowed = false;
                isRLCOperationAllowed = false;
                Debug.Log("[VoiceAssistantManager] Fresh ElectroLab_Main session detected. Introduction state reset.");
            }
        }

        private void PreloadAudioClips()
        {
            if (clipLabIntroduction != null && clipLabIntroduction.loadState != AudioDataLoadState.Loaded)
                clipLabIntroduction.LoadAudioData();
            if (clipDiodeExperiment != null && clipDiodeExperiment.loadState != AudioDataLoadState.Loaded)
                clipDiodeExperiment.LoadAudioData();
            if (clipRLCExperiment != null && clipRLCExperiment.loadState != AudioDataLoadState.Loaded)
                clipRLCExperiment.LoadAudioData();
        }

        private void VerifyAudioListenerAndDriver()
        {
            // Ensure audio listener is active, unpaused and at full volume
            AudioListener.pause = false;
            if (AudioListener.volume < 0.1f)
            {
                AudioListener.volume = 1.0f;
            }

            // Flush / synchronize FMOD audio driver configuration cleanly
            try
            {
                var config = AudioSettings.GetConfiguration();
                AudioSettings.Reset(config);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VoiceAssistantManager] AudioSettings.Reset notice: {ex.Message}");
            }

            Debug.Log($"[VoiceAssistantManager] Audio Pipeline Verified. Driver: {AudioSettings.driverCapabilities}, " +
                      $"Rate: {AudioSettings.outputSampleRate}Hz, SpeakerMode: {AudioSettings.speakerMode}, " +
                      $"Listener volume: {AudioListener.volume}, Listener pause: {AudioListener.pause}");
        }

        private void InitializeAudioSource()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            // Headset-friendly 2D stereo configuration
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f; // 100% 2D: crystal clear in both ears regardless of head orientation
            audioSource.priority = 0;       // Highest priority: never voice-stolen by environment sound effects
            audioSource.volume = narrationVolume;
            audioSource.mute = false;
            audioSource.bypassEffects = true;
            audioSource.bypassListenerEffects = true;
            audioSource.bypassReverbZones = true;
            audioSource.ignoreListenerVolume = false;
            audioSource.ignoreListenerPause = false;
        }

        private void LoadClipsIfNull()
        {
#if UNITY_EDITOR
            if (clipLabIntroduction == null)
            {
                clipLabIntroduction = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/VoiceGuidance/VO_LabIntroduction.mp3");
            }
            if (clipDiodeExperiment == null)
            {
                clipDiodeExperiment = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/VoiceGuidance/VO_DiodeExperiment.mp3");
            }
            if (clipRLCExperiment == null)
            {
                clipRLCExperiment = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/VoiceGuidance/VO_RLCExperiment.mp3");
            }
#endif
        }

        private void FindLocomotionComponents()
        {
            if (cachedXROrigin == null)
            {
                cachedXROrigin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            }

            if (cachedXROrigin != null)
            {
                if (cachedLocomotionRoot == null)
                {
                    cachedLocomotionRoot = cachedXROrigin.transform.Find("Locomotion");
                }

                if (cachedMoveProvider == null)
                {
                    cachedMoveProvider = cachedXROrigin.GetComponentInChildren<DynamicMoveProvider>(true);
                }

                if (cachedTeleportProvider == null)
                {
                    cachedTeleportProvider = cachedXROrigin.GetComponentInChildren<TeleportationProvider>(true);
                }

                if (cachedSnapTurnProvider == null)
                {
                    cachedSnapTurnProvider = cachedXROrigin.GetComponentInChildren<SnapTurnProvider>(true);
                }

                if (cachedContinuousTurnProvider == null)
                {
                    cachedContinuousTurnProvider = cachedXROrigin.GetComponentInChildren<ContinuousTurnProvider>(true);
                }
            }
        }

        /// <summary>
        /// Pauses or restores artificial player locomotion (move, teleport, snap turn)
        /// while keeping XR headset tracking, head movement, and controller ray interactors active.
        /// </summary>
        public void SetLocomotionPaused(bool paused)
        {
            FindLocomotionComponents();

            if (paused)
            {
                isLocomotionPausedForIntro = true;
                if (cachedMoveProvider != null) cachedMoveProvider.enabled = false;
                if (cachedTeleportProvider != null) cachedTeleportProvider.enabled = false;
                if (cachedSnapTurnProvider != null) cachedSnapTurnProvider.enabled = false;
                if (cachedContinuousTurnProvider != null) cachedContinuousTurnProvider.enabled = false;
                Debug.Log("[VoiceAssistantManager] Locomotion paused. Headset tracking and ray interactors remain active.");
            }
            else
            {
                isLocomotionPausedForIntro = false;
                // Only re-enable artificial locomotion if the user is not currently seated on a chair
                if (XRLabChair.CurrentlySeatedChair == null)
                {
                    if (cachedMoveProvider != null) cachedMoveProvider.enabled = true;
                    if (cachedTeleportProvider != null) cachedTeleportProvider.enabled = true;
                    if (cachedSnapTurnProvider != null) cachedSnapTurnProvider.enabled = true;
                    if (cachedLocomotionRoot != null) cachedLocomotionRoot.gameObject.SetActive(true);
                    Debug.Log("[VoiceAssistantManager] Locomotion successfully restored.");
                }
                else
                {
                    Debug.Log("[VoiceAssistantManager] Locomotion unpause requested, but player is currently seated. Locomotion remains managed by chair.");
                }
            }
        }

        /// <summary>
        /// Plays the laboratory welcome introduction. Pauses artificial locomotion for the duration
        /// of the narration and automatically restores it upon completion.
        /// </summary>
        public void PlayLabIntroduction(bool force = false, Action onComplete = null)
        {
            // If already actively playing introduction right now, ignore duplicate triggers
            if (currentNarration == NarrationType.LabIntroduction && audioSource != null && audioSource.isPlaying)
            {
                Debug.Log("[VoiceAssistantManager] Lab introduction is already playing. Repeated trigger ignored.");
                return;
            }

            // Prevent repeated playback from duplicate clicks or events if already finished and not forced
            if (hasPlayedLabIntro && !force)
            {
                Debug.Log("[VoiceAssistantManager] Lab introduction has already finished for this session. Repeated trigger ignored.");
                return;
            }

            hasPlayedLabIntro = true;
            SetLocomotionPaused(true);

            PlayNarrationInternal(NarrationType.LabIntroduction, clipLabIntroduction, () =>
            {
                SetLocomotionPaused(false);
                onComplete?.Invoke();
            });
        }

        /// <summary>
        /// Plays the PN & Zener Diode workstation guidance.
        /// Keeps the player seated and enables experiment operation upon completion.
        /// </summary>
        public void PlayDiodeExperiment(Action onComplete = null)
        {
            isDiodeOperationAllowed = false;

            PlayNarrationInternal(NarrationType.DiodeExperiment, clipDiodeExperiment, () =>
            {
                isDiodeOperationAllowed = true;
                OnDiodeOperationAllowed?.Invoke();
                onComplete?.Invoke();
                Debug.Log("[VoiceAssistantManager] Diode guidance complete. Experiment operation is now allowed.");
            });
        }

        /// <summary>
        /// Plays the R-L-C Series Resonance workstation guidance.
        /// Keeps the player seated and enables experiment operation upon completion.
        /// </summary>
        public void PlayRLCExperiment(Action onComplete = null)
        {
            isRLCOperationAllowed = false;

            PlayNarrationInternal(NarrationType.RLCExperiment, clipRLCExperiment, () =>
            {
                isRLCOperationAllowed = true;
                OnRLCOperationAllowed?.Invoke();
                onComplete?.Invoke();
                Debug.Log("[VoiceAssistantManager] RLC guidance complete. Experiment operation is now allowed.");
            });
        }

        private void PlayNarrationInternal(NarrationType type, AudioClip clip, Action onComplete)
        {
            if (audioSource == null)
            {
                InitializeAudioSource();
            }

            // If already playing the EXACT same narration right now, do not re-trigger
            if (currentNarration == type && audioSource.isPlaying)
            {
                Debug.Log($"[VoiceAssistantManager] Narration {type} is already active.");
                return;
            }

            // Strictly prevent overlapping narrations by stopping any current narration first
            StopNarration(cancelled: true);

            if (clip == null)
            {
                Debug.LogWarning($"[VoiceAssistantManager] AudioClip for {type} is null! Check Audio/VoiceGuidance asset paths.");
                if (type == NarrationType.LabIntroduction)
                {
                    SetLocomotionPaused(false);
                }
                return;
            }

            // Guaranteed preload check: ensure audio data is fully loaded into memory before playing
            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData();
            }

            // Ensure AudioListener is active, unpaused and audible
            AudioListener.pause = false;
            if (AudioListener.volume < 0.1f)
            {
                AudioListener.volume = 1.0f;
            }

            // Ensure AudioSource is enabled and properly unmuted
            if (!audioSource.enabled)
            {
                audioSource.enabled = true;
            }
            audioSource.mute = false;
            audioSource.volume = narrationVolume;
            audioSource.spatialBlend = 0f;
            audioSource.loop = false;

            currentNarration = type;
            audioSource.clip = clip;
            audioSource.Play();

            Debug.Log($"[VoiceAssistantManager] Started playback of {type} ({clip.name}, {clip.length:F1}s). AudioDriver: {AudioSettings.driverCapabilities}, Rate: {AudioSettings.outputSampleRate}Hz");
            OnNarrationStarted?.Invoke(type);

            narrationCoroutine = StartCoroutine(WaitForNarrationRoutine(type, onComplete));
        }

        private IEnumerator WaitForNarrationRoutine(NarrationType type, Action onComplete)
        {
            while (audioSource != null && audioSource.isPlaying)
            {
                yield return null;
            }

            currentNarration = NarrationType.None;
            narrationCoroutine = null;

            Debug.Log($"[VoiceAssistantManager] Finished playback of {type}.");
            OnNarrationCompleted?.Invoke(type);
            onComplete?.Invoke();
        }

        /// <summary>
        /// Safely stops any currently playing narration.
        /// </summary>
        public void StopNarration(bool cancelled = false)
        {
            if (narrationCoroutine != null)
            {
                StopCoroutine(narrationCoroutine);
                narrationCoroutine = null;
            }

            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            var previousNarration = currentNarration;
            currentNarration = NarrationType.None;

            if (previousNarration == NarrationType.LabIntroduction && isLocomotionPausedForIntro)
            {
                SetLocomotionPaused(false);
            }

            if (cancelled && previousNarration != NarrationType.None)
            {
                Debug.Log($"[VoiceAssistantManager] Narration {previousNarration} was cancelled.");
                OnNarrationCancelled?.Invoke(previousNarration);
            }
        }

        /// <summary>
        /// Fast-forwards / finishes the current narration immediately.
        /// Useful for testing callbacks or user skip.
        /// </summary>
        public void SkipCurrentNarration()
        {
            if (audioSource != null && audioSource.isPlaying && narrationCoroutine != null)
            {
                audioSource.time = Mathf.Max(0f, audioSource.clip.length - 0.05f);
            }
        }

        /// <summary>
        /// Resets the introduction state (e.g. for testing or fresh walkthrough).
        /// </summary>
        public void ResetIntroductionState()
        {
            hasPlayedLabIntro = false;
            StopNarration(cancelled: true);
        }

        /// <summary>
        /// Called by XRLabChair when a player successfully sits down.
        /// </summary>
        public void OnChairSeated(XRLabChair chair)
        {
            if (chair == null) return;

            Debug.Log($"[VoiceAssistantManager] OnChairSeated: {chair.ChairName} (Station: {chair.StationType})");

            if (chair.StationType == WorkstationChairType.DiodeStation)
            {
                PlayDiodeExperiment();
            }
            else if (chair.StationType == WorkstationChairType.RLCStation)
            {
                PlayRLCExperiment();
            }
        }

        /// <summary>
        /// Called by XRLabChair when a player stands up.
        /// Safely cancels any ongoing workstation narration.
        /// </summary>
        public void OnChairStood(XRLabChair chair)
        {
            if (chair == null) return;

            Debug.Log($"[VoiceAssistantManager] OnChairStood: {chair.ChairName} (Station: {chair.StationType})");

            if (currentNarration == NarrationType.DiodeExperiment || currentNarration == NarrationType.RLCExperiment)
            {
                Debug.Log($"[VoiceAssistantManager] Player stood up during {currentNarration}. Safely stopping narration.");
                StopNarration(cancelled: true);
            }
        }
    }
}
