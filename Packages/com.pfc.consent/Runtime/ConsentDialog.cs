using System;
using UnityEngine;
using UnityEngine.UI;

namespace PFC.Consent
{
    /// <summary>
    /// Full-screen consent dialog built entirely in code.
    /// Creates its own Canvas overlay with sort order 9999.
    /// </summary>
    public class ConsentDialog : MonoBehaviour
    {
        private Action<bool> _onResult;
        private string _privacyPolicyUrl;
        private GameObject _canvasGO;

        /// <summary>
        /// Initialize the dialog with a privacy URL and result callback.
        /// </summary>
        public void Initialize(string privacyPolicyUrl, Action<bool> onResult)
        {
            _privacyPolicyUrl = privacyPolicyUrl ?? "";
            _onResult = onResult;
            BuildUI();
        }

        private void BuildUI()
        {
            // Create Canvas
            _canvasGO = new GameObject("ConsentCanvas");
            _canvasGO.transform.SetParent(transform, false);

            var canvas = _canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            var scaler = _canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasGO.AddComponent<GraphicRaycaster>();

            // Dark overlay background
            var overlayGO = CreateUIElement("Overlay", _canvasGO.transform);
            var overlayRect = overlayGO.GetComponent<RectTransform>();
            StretchFull(overlayRect);
            var overlayImage = overlayGO.AddComponent<Image>();
            overlayImage.color = new Color(0f, 0f, 0f, 0.75f);

            // Center panel
            var panelGO = CreateUIElement("Panel", overlayGO.transform);
            var panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.1f, 0.2f);
            panelRect.anchorMax = new Vector2(0.9f, 0.8f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var panelImage = panelGO.AddComponent<Image>();
            panelImage.color = new Color(0.95f, 0.95f, 0.97f, 1f);

            // Vertical layout for panel content
            var panelLayout = panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(30, 30, 25, 25);
            panelLayout.spacing = 15;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = false;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // Title
            var titleGO = CreateUIElement("Title", panelGO.transform);
            titleGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 50);
            var titleText = titleGO.AddComponent<Text>();
            titleText.text = "Privacy & Data";
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.fontSize = 28;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = new Color(0.15f, 0.15f, 0.2f, 1f);
            titleText.alignment = TextAnchor.MiddleCenter;

            // Body text
            var bodyGO = CreateUIElement("Body", panelGO.transform);
            bodyGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 160);
            var bodyText = bodyGO.AddComponent<Text>();
            bodyText.text =
                "We value your privacy. This app may collect the following data to improve your experience:\n\n" +
                "\u2022  <b>Analytics</b> — Usage patterns to improve the app\n" +
                "\u2022  <b>Ads Personalization</b> — Tailored ad experiences\n" +
                "\u2022  <b>Crash Reporting</b> — Stability and bug fixes\n\n" +
                "You can change your preferences at any time in Settings.";
            bodyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyText.fontSize = 18;
            bodyText.color = new Color(0.3f, 0.3f, 0.35f, 1f);
            bodyText.alignment = TextAnchor.UpperLeft;
            bodyText.supportRichText = true;
            bodyText.lineSpacing = 1.1f;

            // Privacy Policy button
            var privacyBtnGO = CreateButtonElement("ViewPrivacyPolicy", "View Privacy Policy", panelGO.transform,
                new Color(0.93f, 0.93f, 0.95f, 1f), new Color(0.3f, 0.4f, 0.65f, 1f), 40);
            privacyBtnGO.GetComponent<Button>().onClick.AddListener(OnViewPrivacyPolicyClicked);

            // Spacer
            var spacerGO = CreateUIElement("Spacer", panelGO.transform);
            spacerGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 10);

            // Accept button (green)
            var acceptBtnGO = CreateButtonElement("Accept", "Accept", panelGO.transform,
                new Color(0.2f, 0.7f, 0.35f, 1f), Color.white, 50);
            acceptBtnGO.GetComponent<Button>().onClick.AddListener(OnAcceptClicked);

            // Decline button (gray)
            var declineBtnGO = CreateButtonElement("Decline", "Decline", panelGO.transform,
                new Color(0.55f, 0.55f, 0.6f, 1f), Color.white, 50);
            declineBtnGO.GetComponent<Button>().onClick.AddListener(OnDeclineClicked);
        }

        private void OnViewPrivacyPolicyClicked()
        {
            if (!string.IsNullOrEmpty(_privacyPolicyUrl))
            {
                Application.OpenURL(_privacyPolicyUrl);
            }
            else
            {
                UnityEngine.Debug.LogWarning("[PFC.Consent] Privacy policy URL not configured.");
            }
        }

        private void OnAcceptClicked()
        {
            var callback = _onResult;
            _onResult = null;
            DestroyDialog();
            callback?.Invoke(true);
        }

        private void OnDeclineClicked()
        {
            var callback = _onResult;
            _onResult = null;
            DestroyDialog();
            callback?.Invoke(false);
        }

        private void DestroyDialog()
        {
            Destroy(gameObject);
        }

        #region UI Helpers

        private static GameObject CreateUIElement(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static GameObject CreateButtonElement(string name, string label, Transform parent,
            Color bgColor, Color textColor, float height)
        {
            var btnGO = CreateUIElement(name, parent);
            var btnRect = btnGO.GetComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(0, height);

            var btnImage = btnGO.AddComponent<Image>();
            btnImage.color = bgColor;

            var button = btnGO.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(
                Mathf.Min(bgColor.r + 0.1f, 1f),
                Mathf.Min(bgColor.g + 0.1f, 1f),
                Mathf.Min(bgColor.b + 0.1f, 1f),
                1f);
            colors.pressedColor = new Color(
                Mathf.Max(bgColor.r - 0.1f, 0f),
                Mathf.Max(bgColor.g - 0.1f, 0f),
                Mathf.Max(bgColor.b - 0.1f, 0f),
                1f);
            button.colors = colors;

            var textGO = CreateUIElement("Text", btnGO.transform);
            var textRect = textGO.GetComponent<RectTransform>();
            StretchFull(textRect);

            var text = textGO.AddComponent<Text>();
            text.text = label;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 20;
            text.fontStyle = FontStyle.Bold;
            text.color = textColor;
            text.alignment = TextAnchor.MiddleCenter;

            return btnGO;
        }

        #endregion
    }
}
