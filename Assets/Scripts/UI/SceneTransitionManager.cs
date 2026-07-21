using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardCastle.UI
{
    public class SceneTransitionManager : MonoBehaviour
    {
        public float fadeOutDuration = 0.28f;
        public float fadeInDuration = 0.28f;
        public Color fadeColor = Color.black;

        private static SceneTransitionManager instance;

        private CanvasGroup fadeGroup;
        private Image fadeImage;
        private bool isTransitioning;

        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return;

            GetOrCreate().LoadSceneInternal(sceneName);
        }

        public static void LoadScene(int buildIndex)
        {
            GetOrCreate().LoadSceneInternal(buildIndex);
        }

        private static SceneTransitionManager GetOrCreate()
        {
            if (instance != null) return instance;

            GameObject managerObject = new GameObject("SceneTransitionManager");
            instance = managerObject.AddComponent<SceneTransitionManager>();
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
            BuildFadeCanvas();
            SetFade(0f, false);
        }

        private void LoadSceneInternal(string sceneName)
        {
            if (isTransitioning) return;

            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private void LoadSceneInternal(int buildIndex)
        {
            if (isTransitioning) return;

            StartCoroutine(LoadSceneRoutine(buildIndex));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            isTransitioning = true;
            yield return FadeTo(1f, fadeOutDuration);

            Time.timeScale = 1f;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            while (operation != null && !operation.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return FadeTo(0f, fadeInDuration);
            isTransitioning = false;
        }

        private IEnumerator LoadSceneRoutine(int buildIndex)
        {
            isTransitioning = true;
            yield return FadeTo(1f, fadeOutDuration);

            Time.timeScale = 1f;
            AsyncOperation operation = SceneManager.LoadSceneAsync(buildIndex);
            while (operation != null && !operation.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return FadeTo(0f, fadeInDuration);
            isTransitioning = false;
        }

        private IEnumerator FadeTo(float targetAlpha, float duration)
        {
            BuildFadeCanvas();
            bool blocksRaycasts = targetAlpha > 0f;
            if (fadeGroup != null) fadeGroup.blocksRaycasts = true;

            float startAlpha = fadeGroup != null ? fadeGroup.alpha : 0f;
            float safeDuration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                SetFade(Mathf.Lerp(startAlpha, targetAlpha, eased), true);
                yield return null;
            }

            SetFade(targetAlpha, blocksRaycasts);
        }

        private void BuildFadeCanvas()
        {
            if (fadeGroup != null && fadeImage != null) return;

            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            if (fadeGroup == null)
            {
                fadeGroup = GetComponent<CanvasGroup>();
                if (fadeGroup == null) fadeGroup = gameObject.AddComponent<CanvasGroup>();
            }

            if (fadeImage == null)
            {
                GameObject fadeObject = new GameObject("BlackFade");
                fadeObject.transform.SetParent(transform, false);
                fadeImage = fadeObject.AddComponent<Image>();
                fadeImage.color = fadeColor;
                fadeImage.raycastTarget = true;

                RectTransform rect = fadeObject.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
        }

        private void SetFade(float alpha, bool blocksRaycasts)
        {
            if (fadeGroup == null) return;

            fadeGroup.alpha = Mathf.Clamp01(alpha);
            fadeGroup.interactable = blocksRaycasts;
            fadeGroup.blocksRaycasts = blocksRaycasts;
            if (fadeImage != null) fadeImage.color = fadeColor;
        }
    }
}
