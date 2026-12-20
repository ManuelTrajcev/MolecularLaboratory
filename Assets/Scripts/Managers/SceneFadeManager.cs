using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolecularLab.Managers
{
    public class SceneFadeManager : MonoBehaviour
    {
        public static SceneFadeManager Instance { get; private set; }
        public static bool IsTransitioning => Instance != null && Instance._transitioning;

        [SerializeField, Min(0f)] private float fadeOutDuration = 0.35f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.35f;
        [SerializeField] private Color fadeColor = Color.black;

        private GameObject _overlay;
        private Image _fadeImage;
        private bool _transitioning;

        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return;

            EnsureInstance().LoadSceneWithFade(sceneName);
        }

        private static SceneFadeManager EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject("SceneFadeManager");
            return go.AddComponent<SceneFadeManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            if (transform.parent != null)
                transform.SetParent(null);

            DontDestroyOnLoad(gameObject);
            CreateOverlay();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (_overlay != null)
                Destroy(_overlay);
        }

        private void LoadSceneWithFade(string sceneName)
        {
            if (_transitioning)
                return;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"Cannot load scene '{sceneName}'. Check the build profile's scene list.", this);
                return;
            }

            _transitioning = true;
            StartCoroutine(Transition(sceneName));
        }

        private IEnumerator Transition(string sceneName)
        {
            SetFadeAlpha(0f);
            _overlay.SetActive(true);

            try
            {
                yield return Fade(0f, 1f, fadeOutDuration);

                var load = SceneManager.LoadSceneAsync(sceneName);
                if (load != null)
                    yield return load;

                yield return Fade(1f, 0f, fadeInDuration);
            }
            finally
            {
                _overlay.SetActive(false);
                _transitioning = false;
            }
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                SetFadeAlpha(Mathf.Lerp(from, to, progress));
                yield return null;
            }

            SetFadeAlpha(to);
        }

        private void CreateOverlay()
        {
            _overlay = new GameObject("Scene Fade Overlay", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _overlay.SetActive(false);

            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            // Consume pointer input while the transition covers the menu or the laboratory.
            var surface = new GameObject("Fade Surface", typeof(RectTransform), typeof(Image), typeof(EventTrigger));
            surface.transform.SetParent(_overlay.transform, false);

            _fadeImage = surface.GetComponent<Image>();
            var rect = _fadeImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            SetFadeAlpha(0f);
            DontDestroyOnLoad(_overlay);
        }

        private void SetFadeAlpha(float alpha)
        {
            Color color = fadeColor;
            color.a = alpha;
            _fadeImage.color = color;
        }
    }
}
