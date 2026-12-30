using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FortniteEmoteWheel.Classes.EzVersionChecking;

internal class PromotionManager : MonoBehaviour
{
    public TextMeshProUGUI TextObj;

    private GameObject imageObj;
    private GameObject stumpObj;
    private Image uiImage;
    public static PromotionManager Instance { get; private set; }

    private void Awake() => Instance = this;

    public void Start() => GorillaTagger.OnPlayerSpawned(SpawnStumpObj);

    private void Update()
    {
        if (stumpObj != null && Camera.main != null)
        {
            stumpObj.transform.LookAt(Camera.main.transform.position);
            stumpObj.transform.Rotate(0f, 180f, 0f);
        }

        if (uiImage != null && VRRig.LocalRig != null)
            uiImage.color = VRRig.LocalRig.playerColor;
    }

    public void SpawnStumpObj()
    {
        stumpObj = new GameObject("DEEZEMOTEWHEELPromoStump");
        Canvas canvas = stumpObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        CanvasScaler scaler = stumpObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 20f;
        stumpObj.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = stumpObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(2f, 2f);
        stumpObj.transform.position = new Vector3(-66.9419f, 13f, -82.6273f);
        stumpObj.transform.localScale = Vector3.one * 0.002f;
        stumpObj.transform.Rotate(0f, 180f, 0f);

        GameObject bgObj = new("Background");
        bgObj.transform.SetParent(stumpObj.transform, false);

        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.8f);
        bgImage.raycastTarget = false;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(400f, 300f);
        bgRect.localScale = Vector3.one;
        bgRect.anchoredPosition = Vector2.zero;

        TextObj = new GameObject("Text").AddComponent<TextMeshProUGUI>();
        TextObj.transform.SetParent(stumpObj.transform, false);
        TextObj.text = EmoteBundle.Status;

        TextObj.fontSize = 50f;
        TextObj.color = Color.paleVioletRed;
        TextObj.alignment = TextAlignmentOptions.Center;
        RectTransform textRect = TextObj.GetComponent<RectTransform>();
        textRect.anchoredPosition = new Vector2(0f, -50f);
        textRect.sizeDelta = new Vector2(400f, 200f);

        StartCoroutine(FinishWhenBundleLoads());
    }

    private IEnumerator FinishWhenBundleLoads()
    {
        while (EmoteBundle.Bundle == null)
        {
            if (!VersionCheckingInitializer.VersionOutdated)
                TextObj.text = EmoteBundle.Status;

            yield return null;
        }

        TMP_FontAsset font = LoadFont("comicbd");
        if (font != null)
            TextObj.font = font;

        if (!VersionCheckingInitializer.VersionOutdated)
            TextObj.text =
                    $"<color=black>Deez's</color>\n<color=blue>{Constants.Name}</color>\n<color=white>Made By</color> <color=black>Deez</color>";

        Texture2D tex = Plugin.LoadBundleAsset<Texture2D>("emote");

        if (tex == null)
            yield break;

        imageObj = new GameObject("EmoteIcon");
        imageObj.transform.SetParent(stumpObj.transform, false);
        uiImage = imageObj.AddComponent<Image>();

        RectTransform imgRect = imageObj.GetComponent<RectTransform>();

        float targetHeight = 100f;
        float aspect = (float)tex.width / tex.height;
        float targetWidth = targetHeight * aspect * 1f;

        imgRect.sizeDelta = new Vector2(targetWidth, targetHeight);
        imgRect.anchoredPosition = new Vector2(0f, 80f);

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        uiImage.sprite = sprite;
    }

    public static TMP_FontAsset LoadFont(string name)
    {
        Font font = Plugin.LoadBundleAsset<Font>(name);

        return font != null ? TMP_FontAsset.CreateFontAsset(font) : null;
    }
}