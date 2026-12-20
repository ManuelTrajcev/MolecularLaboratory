using UnityEngine;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    [DisallowMultipleComponent]
    public sealed class CompletionCelebration : MaskableGraphic
    {
        private const int BurstCount = 16;
        private const int ShowerCount = 14;
        private const int RibbonSegments = 5;

        private static readonly Color32[] PaperColors =
        {
            new(255, 198, 35, 255),
            new(47, 236, 187, 255),
            new(255, 112, 106, 255)
        };

        // Positions are measured from the center of the 1672 x 941 reference frame.
        private static readonly Vector2[] StillPositions =
        {
            new(50f, 308f), new(101f, 372f), new(324f, 427f), new(475f, 319f),
            new(578f, 374f), new(622f, 305f), new(749f, 163f), new(704f, 76f),
            new(618f, 0f), new(196f, -10f), new(69f, 52f), new(42f, -82f)
        };

        private static readonly float[] ChimeNotes = { 523.251f, 659.255f, 783.991f, 1046.502f };

        private struct Ribbon
        {
            public Vector2 Origin;
            public Vector2 Velocity;
            public float Delay;
            public float Lifetime;
            public float Period;
            public float Length;
            public float Width;
            public float Angle;
            public float Spin;
            public float Twist;
            public float Flip;
            public float Curve;
            public float Sway;
            public Color32 Paper;
        }

        private readonly Ribbon[] _ribbons = new Ribbon[BurstCount + ShowerCount];
        private AudioSource _audioSource;
        private AudioClip _chime;
        private uint _randomState;
        private double _startedAt;
        private float _elapsed;
        private bool _playing;
        private bool _reducedMotion;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void Play(bool reducedMotion)
        {
            if (!isActiveAndEnabled)
                return;

            _randomState = 0xA7E781C3u;
            for (int i = 0; i < _ribbons.Length; i++)
                _ribbons[i] = i < BurstCount ? CreateBurst(i) : CreateShower(i - BurstCount);

            _elapsed = 0f;
            _startedAt = Time.unscaledTimeAsDouble;
            _reducedMotion = reducedMotion;
            _playing = true;
            SetVerticesDirty();
            PlayChime();
        }

        private void Update()
        {
            if (!_playing || _reducedMotion)
                return;

            _elapsed = (float)(Time.unscaledTimeAsDouble - _startedAt);
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            _playing = false;
            if (_audioSource != null)
                _audioSource.Stop();
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            if (_chime != null)
                Destroy(_chime);
            base.OnDestroy();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!_playing)
                return;

            if (_reducedMotion)
            {
                for (int i = 0; i < StillPositions.Length; i++)
                {
                    ref readonly Ribbon ribbon = ref _ribbons[i];
                    DrawRibbon(mesh, ribbon, StillPositions[i], ribbon.Angle, ribbon.Twist, 1f);
                }
                return;
            }

            for (int i = 0; i < _ribbons.Length; i++)
            {
                ref readonly Ribbon ribbon = ref _ribbons[i];
                float age = _elapsed - ribbon.Delay;
                if (age < 0f)
                    continue;

                bool shower = i >= BurstCount;
                if (shower)
                    age %= ribbon.Period;
                if (age >= ribbon.Lifetime)
                    continue;

                float opacity = Mathf.SmoothStep(0f, 1f, age / (shower ? 0.33f : 0.08f))
                    * Mathf.SmoothStep(0f, 1f, (ribbon.Lifetime - age) / 0.47f);
                Vector2 position = ribbon.Origin + ribbon.Velocity * age;
                position.x += ribbon.Sway * Mathf.Sin(age * 2.7f + ribbon.Twist);
                position.y -= (shower ? 5f : 170f) * age * age;
                opacity *= Mathf.SmoothStep(0f, 1f, (position.x - 40f) / 34f)
                    * Mathf.SmoothStep(0f, 1f, (808f - position.x) / 40f)
                    * Mathf.SmoothStep(0f, 1f, (452f - position.y) / 36f)
                    * Mathf.SmoothStep(0f, 1f, (position.y + 170f) / 48f);

                DrawRibbon(mesh, ribbon, position, ribbon.Angle + ribbon.Spin * age,
                    ribbon.Twist + ribbon.Flip * age, opacity * (shower ? 0.86f : 1f));
            }
        }

        private static void DrawRibbon(VertexHelper mesh, in Ribbon ribbon, Vector2 position,
            float angle, float twist, float opacity)
        {
            if (opacity <= 0.005f)
                return;

            Vector2 lengthAxis = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 widthAxis = new(-lengthAxis.y, lengthAxis.x);
            int firstVertex = mesh.currentVertCount;
            for (int segment = 0; segment <= RibbonSegments; segment++)
            {
                float along = segment / (float)RibbonSegments - 0.5f;
                float fold = twist + along * ribbon.Curve;
                float face = Mathf.Cos(fold);
                float edgeDepth = Mathf.Sin(fold);
                float bow = Mathf.Sin(along * Mathf.PI) * ribbon.Width * 0.43f;
                float halfWidth = 0.5f * ribbon.Width * (0.88f + 0.12f * (1f - Mathf.Abs(along) * 2f));

                Vector2 middle = position + along * ribbon.Length * lengthAxis + bow * widthAxis;
                Vector2 edge = halfWidth * (face * widthAxis + edgeDepth * 0.23f * lengthAxis);
                Color lit = (Color)ribbon.Paper;
                lit *= face < 0f ? 0.72f : 0.95f;
                float glint = Mathf.Max(0f, Mathf.Cos(fold - 0.4f)) * 0.39f;
                Color leftColor = Color.Lerp(lit, Color.white, glint * (0.62f - edgeDepth * 0.22f));
                Color rightColor = Color.Lerp(lit, Color.white, glint * (0.9f + edgeDepth * 0.2f));
                leftColor.a = rightColor.a = opacity;
                mesh.AddVert(middle - edge, leftColor, Vector2.zero);
                mesh.AddVert(middle + edge, rightColor, Vector2.zero);

                if (segment == 0)
                    continue;

                int previous = firstVertex + (segment - 1) * 2;
                mesh.AddTriangle(previous, previous + 2, previous + 1);
                mesh.AddTriangle(previous + 1, previous + 2, previous + 3);
            }
        }

        private Ribbon CreateBurst(int index)
        {
            Ribbon ribbon = CreateRibbon(index);
            // Fan out from the rim at staggered heights instead of bunching at the apex.
            float lane = index / (BurstCount - 1f);
            float reach = (lane - .5f) * 2;
            ribbon.Origin = new Vector2(363 + reach * 205, Range(-109f, -72f));
            float rise = 572f - 220f * Mathf.Pow(Mathf.Abs(reach), 3) + Range(-55f, 65f);
            ribbon.Velocity = new Vector2(96 * reach + Range(-13f, 13f), rise);
            ribbon.Delay = Range(0.02f, 0.24f);
            ribbon.Lifetime = Range(1.8f, 3.1f);
            return ribbon;
        }

        private Ribbon CreateShower(int index)
        {
            Ribbon ribbon = CreateRibbon(index + 1);
            float x = index < 5 ? Range(70f, 185f) : Range(577f, 756f);
            if (index >= 11)
                x = Range(246f, 570f);

            ribbon.Origin = new Vector2(x, index >= 11 ? Range(408f, 438f) : Range(304f, 420f));
            ribbon.Velocity = new Vector2(Range(-15f, 15f), Range(-105f, -73f));
            ribbon.Delay = 0.15f + (index * 5 % ShowerCount) * 0.23f + Range(0f, 0.28f);
            ribbon.Lifetime = index >= 11 ? Range(1.05f, 1.63f) : Range(2.6f, 3.9f);
            ribbon.Period = Range(5.2f, 6.5f);
            return ribbon;
        }

        private Ribbon CreateRibbon(int index)
        {
            float spin = Range(0.63f, 2.15f);
            float flip = Range(2.1f, 4.3f);
            return new Ribbon
            {
                Length = Range(25f, 47f),
                Width = Range(12f, 22f),
                Angle = Range(0f, 2f * Mathf.PI),
                Spin = index % 2 == 0 ? spin : -spin,
                Twist = Range(-Mathf.PI, Mathf.PI),
                Flip = index % 3 == 0 ? flip : -flip,
                Curve = Range(0.5f, 1.45f),
                Sway = Range(7f, 25f),
                Paper = PaperColors[index % PaperColors.Length]
            };
        }

        private float Range(float minimum, float maximum)
        {
            // Xorshift32 keeps the effect independent of the game's random state.
            _randomState ^= _randomState << 13;
            _randomState ^= _randomState >> 17;
            _randomState ^= _randomState << 5;
            return minimum + (maximum - minimum) * ((_randomState >> 8) * (1f / 16777216f));
        }

        private void PlayChime()
        {
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
                _audioSource.volume = 0.36f;
            }

            if (_chime == null)
                _chime = CreateChime();

            _audioSource.Stop();
            _audioSource.clip = _chime;
            _audioSource.Play();
        }

        private static AudioClip CreateChime()
        {
            const int sampleRate = 44100;
            const float noteLength = 0.43f;
            const float spacing = 0.105f;
            int noteSamples = Mathf.CeilToInt(noteLength * sampleRate);
            int sampleCount = Mathf.CeilToInt((noteLength + spacing * (ChimeNotes.Length - 1)) * sampleRate);
            var samples = new float[sampleCount];

            for (int note = 0; note < ChimeNotes.Length; note++)
            {
                int start = Mathf.RoundToInt(note * spacing * sampleRate);
                float angularFrequency = ChimeNotes[note] * 2f * Mathf.PI / sampleRate;
                float level = 0.21f - 0.024f * note;
                for (int sample = 0; sample < noteSamples && start + sample < samples.Length; sample++)
                {
                    float time = sample / (float)sampleRate;
                    float attack = Mathf.SmoothStep(0f, 1f, time / 0.017f);
                    float release = Mathf.SmoothStep(0f, 1f, (noteLength - time) / 0.13f);
                    float phase = sample * angularFrequency;
                    float tone = Mathf.Sin(phase) + 0.16f * Mathf.Exp(-18f * time) * Mathf.Sin(2.01f * phase);
                    samples[start + sample] += tone * level * attack * release * Mathf.Exp(-7.7f * time);
                }
            }

            var clip = AudioClip.Create("Level completion chime", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
