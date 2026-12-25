using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Единая точка переходов. Игровые сцены загружаются асинхронно под экраном
/// загрузки; экран закрывается только после подготовки навигационной сетки.
/// </summary>
public static class SceneLoader
{
    private static LoadingDriver driver;

    public static void Load(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            throw new System.ArgumentException("Scene name cannot be empty.", nameof(sceneName));

        if (sceneName == "MainMenu")
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        if (driver != null)
            return;

        GameObject host = new GameObject("Scene Loading Controller");
        Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<LoadingDriver>();
        driver.Begin(sceneName);
    }

    public static void LoadMainMenu()
    {
        Load("MainMenu");
    }

    public static void ReportWorldPreparation(float progress)
    {
        if (driver != null)
            driver.SetProgress(Mathf.Lerp(0.78f, 0.98f, Mathf.Clamp01(progress)));
    }

    public static void NotifyWorldReady()
    {
        if (driver != null)
            driver.Finish();
    }

    public sealed class LoadingDriver : MonoBehaviour
    {
        private Canvas canvas;
        private Image progressFill;
        private Text status;
        private bool worldReady;
        private float progress;

        public void Begin(string sceneName)
        {
            CreateScreen();
            StartCoroutine(LoadRoutine(sceneName));
        }

        public void SetProgress(float value)
        {
            progress = Mathf.Max(progress, Mathf.Clamp01(value));
            if (progressFill != null)
                progressFill.fillAmount = progress;
        }

        public void Finish()
        {
            worldReady = true;
            SetProgress(1f);
            if (status != null)
                status.text = LocalizationManager.Get("LOADING_READY");
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            SetProgress(0.04f);
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
            {
                Debug.LogError("Не удалось начать загрузку сцены: " + sceneName);
                Destroy(gameObject);
                driver = null;
                yield break;
            }

            operation.allowSceneActivation = false;
            while (operation.progress < 0.9f)
            {
                SetProgress(0.04f + operation.progress / 0.9f * 0.68f);
                yield return null;
            }

            SetProgress(0.74f);
            operation.allowSceneActivation = true;
            while (!operation.isDone)
                yield return null;

            float timeout = 30f;
            while (!worldReady && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (!worldReady)
                Debug.LogWarning("Подготовка навигации не подтвердила готовность за 30 секунд. Экран загрузки будет закрыт.");

            yield return new WaitForSecondsRealtime(0.15f);
            driver = null;
            Destroy(gameObject);
        }

        private void CreateScreen()
        {
            GameSettings.Apply();
            LocalizationManager.LoadLanguage(GameSettings.Language);

            GameObject canvasObject = new GameObject("Loading Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateImage(canvasObject.transform, "Background", new Color(0.055f, 0.075f, 0.06f, 1f));
            Stretch(background.rectTransform);

            Text title = CreateText(canvasObject.transform, "Title", LocalizationManager.Get("LOADING_TITLE"), 42, FontStyle.Bold);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0.1f, 0.56f);
            titleRect.anchorMax = new Vector2(0.9f, 0.68f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            status = CreateText(canvasObject.transform, "Status", LocalizationManager.Get("LOADING_PREPARING"), 23, FontStyle.Normal);
            RectTransform statusRect = status.rectTransform;
            statusRect.anchorMin = new Vector2(0.1f, 0.42f);
            statusRect.anchorMax = new Vector2(0.9f, 0.51f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = Vector2.zero;

            Image track = CreateImage(canvasObject.transform, "Progress Track", new Color(0.18f, 0.23f, 0.18f, 1f));
            RectTransform trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0.22f, 0.34f);
            trackRect.anchorMax = new Vector2(0.78f, 0.37f);
            trackRect.offsetMin = Vector2.zero;
            trackRect.offsetMax = Vector2.zero;

            progressFill = CreateImage(track.transform, "Progress Fill", new Color(0.62f, 0.75f, 0.43f, 1f));
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.fillAmount = 0.02f;
            Stretch(progressFill.rectTransform);
        }

        private static Image CreateImage(Transform parent, string objectName, Color color)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string objectName, string value, int size, FontStyle style)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = new Color(0.91f, 0.91f, 0.82f, 1f);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
