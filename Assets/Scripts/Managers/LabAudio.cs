using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MolecularLab.Managers
{
    internal enum LabCue
    {
        Click, Back, Open, Select, Locked, Sample, Combine, PickUp, Place, Undo,
        Retry, Hint, Correct, Reaction, Success, Finale
    }

    internal sealed class LabAudio : MonoBehaviour
    {
        private const string ResourcePath = "LabAudio/";
        private const float MusicVolume = 0.27f;
        private const float MusicFadeSeconds = 0.95f;
        private const float DuckedMusicGain = 0.48f;
        private const int EffectVoiceCount = 3;
        private static readonly string[] MusicTracks = { "Discovery", "Experiment" };
        private static readonly LabCue[] Cues = (LabCue[])Enum.GetValues(typeof(LabCue));
        private static LabAudio _instance;

        private readonly AudioSource[] _musicSources = new AudioSource[MusicTracks.Length];
        private readonly float[] _musicGains = new float[MusicTracks.Length];
        private readonly AudioSource[] _effectSources = new AudioSource[EffectVoiceCount];
        private readonly int[] _effectPriorities = new int[EffectVoiceCount];
        private readonly AudioClip[] _effects = new AudioClip[Cues.Length];
        private readonly float[] _nextCueTime = new float[Cues.Length];
        private readonly System.Random _pitchVariation = new System.Random();

        private int _musicTrack = -1;
        private float _duckUntil;
        private float _musicDuckGain = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (_instance == null)
                new GameObject("Lab Audio").AddComponent<LabAudio>();
        }

        internal static void Play(LabCue cue)
        {
            if (_instance != null)
                _instance.PlayEffect(cue);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            for (int index = 0; index < _musicSources.Length; index++)
            {
                AudioSource source = AddSource();
                source.loop = true;
                source.volume = 0f;
                _musicSources[index] = source;
            }

            for (int index = 0; index < _effectSources.Length; index++)
                _effectSources[index] = AddSource();

            foreach (LabCue cue in Cues)
                _effects[(int)cue] = Resources.Load<AudioClip>(ResourcePath + "Effects/" + cue);

            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        // Entering Play Mode can make the first scene active before we subscribe.
        private void Start() => PlayMusicFor(SceneManager.GetActiveScene());

        private void OnDestroy()
        {
            if (_instance != this)
                return;

            SceneManager.activeSceneChanged -= OnSceneChanged;
            _instance = null;
        }

        private AudioSource AddSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void OnSceneChanged(Scene previous, Scene current) => PlayMusicFor(current);

        private void PlayMusicFor(Scene scene)
        {
            int track = scene.name switch
            {
                "MainMenu" or "LevelSelection" => 0,
                "Laboratory - new models" => 1,
                _ => -1
            };

            if (track == _musicTrack)
                return;

            _musicTrack = track;
            if (track < 0)
                return;

            AudioSource source = _musicSources[track];
            if (source.clip == null)
                source.clip = Resources.Load<AudioClip>(ResourcePath + MusicTracks[track]);

            if (source.clip != null && !source.isPlaying)
                source.Play();
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            bool ducking = Time.unscaledTime < _duckUntil;
            float duckTarget = ducking ? DuckedMusicGain : 1f;
            _musicDuckGain = Mathf.MoveTowards(_musicDuckGain, duckTarget, delta / (ducking ? 0.12f : 0.7f));

            for (int index = 0; index < _musicSources.Length; index++)
            {
                AudioSource source = _musicSources[index];
                float target = index == _musicTrack ? 1f : 0f;
                float gain = Mathf.MoveTowards(_musicGains[index], target, delta / MusicFadeSeconds);
                _musicGains[index] = gain;
                float volume = MusicVolume * gain * _musicDuckGain;
                if (source.volume != volume)
                    source.volume = volume;
                if (gain == 0f && target == 0f && source.isPlaying)
                    source.Stop();
            }
        }

        private void PlayEffect(LabCue cue)
        {
            int index = (int)cue;
            AudioClip clip = _effects[index];
            float now = Time.unscaledTime;
            if (clip == null || now < _nextCueTime[index])
                return;

            int priority = cue switch
            {
                LabCue.Success or LabCue.Finale => 3,
                LabCue.Correct or LabCue.Reaction => 2,
                LabCue.Locked or LabCue.Hint or LabCue.Retry => 1,
                _ => 0
            };

            int voice = FindVoice(priority);
            if (voice < 0)
                return;

            bool varyPitch = cue is LabCue.Click or LabCue.Open or LabCue.Select or LabCue.Sample or LabCue.Combine
                or LabCue.PickUp or LabCue.Place or LabCue.Undo;
            AudioSource source = _effectSources[voice];
            source.Stop();
            source.clip = clip;
            source.pitch = varyPitch ? 0.97f + (float)_pitchVariation.NextDouble() * 0.06f : 1f;
            source.volume = cue switch
            {
                LabCue.Click => 0.46f,
                LabCue.Open => 0.25f,
                LabCue.Sample => 0.28f,
                LabCue.Correct or LabCue.Reaction or LabCue.Success or LabCue.Finale => 0.43f,
                _ => 0.31f
            };
            source.Play();

            _effectPriorities[voice] = priority;
            _nextCueTime[index] = now + (varyPitch ? 0.11f : 0.2f);
            if (cue is LabCue.Correct or LabCue.Success or LabCue.Finale)
                _duckUntil = Mathf.Max(_duckUntil, now + Mathf.Min(clip.length, 4f));
        }

        private int FindVoice(int priority)
        {
            int voice = -1;
            int lowestPriority = priority;
            for (int index = 0; index < _effectSources.Length; index++)
            {
                if (!_effectSources[index].isPlaying)
                    return index;

                if (_effectPriorities[index] < lowestPriority)
                {
                    voice = index;
                    lowestPriority = _effectPriorities[index];
                }
            }

            return voice;
        }
    }
}
