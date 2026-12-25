using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AdPopupManager : MonoBehaviour
{
    [Header("UI Layer & Font")]
    [SerializeField] private RectTransform adsContainer;
    [SerializeField] private TMP_FontAsset uiFont;

    [Header("Ad Spawn Settings")]
    [SerializeField] private float firstAdDelay = 2.6f;
    [SerializeField] private float minSpawnInterval = 2.3f;
    [SerializeField] private float maxSpawnInterval = 4.2f;
    [SerializeField] private int maxSimultaneousAds = 20;

    [Header("Optional Extra Ad Images (auto-loads Resources/Ads too)")]
    [SerializeField] private Texture2D[] extraAdTextures;

    private readonly List<RectTransform> _activeAds = new List<RectTransform>();
    private readonly List<Texture2D> _adPool = new List<Texture2D>();
    private Texture2D _fallbackTexture;
    private float _nextSpawnTimer;

    public int ActiveAdCount => _activeAds.Count;

    private void Awake()
    {
        ReloadAdTextures();
        _nextSpawnTimer = firstAdDelay;
    }

    private void OnDestroy()
    {
        if (_fallbackTexture != null)
        {
            Destroy(_fallbackTexture);
        }
    }

    public void ReloadAdTextures()
    {
        _adPool.Clear();

        Texture2D[] fromResources = Resources.LoadAll<Texture2D>("Ads");
        if (fromResources != null)
        {
            foreach (Texture2D tex in fromResources)
            {
                if (tex != null && !_adPool.Contains(tex))
                {
                    _adPool.Add(tex);
                }
            }
        }

        if (extraAdTextures != null)
        {
            foreach (Texture2D tex in extraAdTextures)
            {
                if (tex != null && !_adPool.Contains(tex))
                {
                    _adPool.Add(tex);
                }
            }
        }

        if (_adPool.Count == 0)
        {
            if (_fallbackTexture == null)
            {
                _fallbackTexture = BuildFallbackTexture();
            }
            _adPool.Add(_fallbackTexture);
        }
    }

    public void ResetAds()
    {
        for (int i = _activeAds.Count - 1; i >= 0; i--)
        {
            if (_activeAds[i] != null)
            {
                Destroy(_activeAds[i].gameObject);
            }
        }
        _activeAds.Clear();
        _nextSpawnTimer = firstAdDelay;
    }

    public void TickSpawning(float deltaTime, float elapsedRunTime)
    {
        if (adsContainer == null || _activeAds.Count >= maxSimultaneousAds)
        {
            return;
        }

        _nextSpawnTimer -= deltaTime;
        if (_nextSpawnTimer <= 0f)
        {
            SpawnAdPopup();

            float speedUp = Mathf.Clamp01(elapsedRunTime / 45f);
            float low = Mathf.Lerp(minSpawnInterval, 1.55f, speedUp);
            float high = Mathf.Lerp(maxSpawnInterval, 2.75f, speedUp);
            _nextSpawnTimer = Random.Range(low, high);
        }
    }

    public bool IsScreenPointBlockedByAd(Vector2 screenPosition)
    {
        for (int i = _activeAds.Count - 1; i >= 0; i--)
        {
            RectTransform adRect = _activeAds[i];
            if (adRect == null)
            {
                _activeAds.RemoveAt(i);
                continue;
            }

            if (adRect.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(adRect, screenPosition, null))
            {
                return true;
            }
        }

        return false;
    }

    public RectTransform SpawnAdPopup()
    {
        if (adsContainer == null)
        {
            return null;
        }

        if (_adPool.Count == 0)
        {
            ReloadAdTextures();
        }

        Texture2D chosenTex = _adPool[Random.Range(0, _adPool.Count)];
        float aspect = (chosenTex != null && chosenTex.height > 0)
            ? Mathf.Clamp(chosenTex.width / (float)chosenTex.height, 0.48f, 2.2f)
            : 1.4f;

        float baseScale = Random.Range(270f, 360f);
        float imgWidth = aspect >= 1f ? baseScale * Mathf.Sqrt(aspect) : baseScale * aspect;
        float imgHeight = imgWidth / aspect;
        float width = Mathf.Clamp(imgWidth + 6f, 220f, 480f);
        float height = Mathf.Clamp(imgHeight + 29f, 200f, 480f);

        Vector2 containerSize = adsContainer.rect.size;
        if (containerSize.x < 100f || containerSize.y < 100f)
        {
            containerSize = new Vector2(1920f, 1080f);
        }

        float maxX = Mathf.Max(60f, (containerSize.x - width) * 0.5f - 28f);
        float maxYTop = Mathf.Max(40f, (containerSize.y - height) * 0.5f - 95f);
        float maxYBottom = Mathf.Max(40f, (containerSize.y - height) * 0.5f - 28f);

        Vector2 randomPos = new Vector2(
            Random.Range(-maxX, maxX),
            Random.Range(-maxYBottom, maxYTop));

        // Window root (catches clicks so clicking the ad never gives ball impulse and never closes the ad)
        GameObject adGo = new GameObject($"AdPopup_{_activeAds.Count + 1}");
        adGo.transform.SetParent(adsContainer, false);

        RectTransform adRt = adGo.AddComponent<RectTransform>();
        adRt.anchorMin = new Vector2(0.5f, 0.5f);
        adRt.anchorMax = new Vector2(0.5f, 0.5f);
        adRt.pivot = new Vector2(0.5f, 0.5f);
        adRt.sizeDelta = new Vector2(width, height);
        adRt.anchoredPosition = randomPos;

        Image borderImg = adGo.AddComponent<Image>();
        borderImg.color = new Color(0.92f, 0.94f, 0.98f, 0.98f);
        borderImg.raycastTarget = true;

        // Top bar
        GameObject headerGo = new GameObject("Header");
        headerGo.transform.SetParent(adGo.transform, false);
        RectTransform headerRt = headerGo.AddComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 26f);
        Image headerImg = headerGo.AddComponent<Image>();
        headerImg.color = new Color(0.12f, 0.16f, 0.26f, 1f);
        headerImg.raycastTarget = true;

        if (uiFont != null)
        {
            GameObject titleGo = new GameObject("AdLabel");
            titleGo.transform.SetParent(headerGo.transform, false);
            RectTransform titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.offsetMin = new Vector2(8f, 0f);
            titleRt.offsetMax = new Vector2(-30f, 0f);

            TextMeshProUGUI titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            titleTmp.font = uiFont;
            titleTmp.text = "РЕКЛАМА";
            titleTmp.fontSize = 14f;
            titleTmp.color = new Color(0.78f, 0.84f, 0.94f, 1f);
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.raycastTarget = false;
        }

        // Ad picture body
        GameObject bodyGo = new GameObject("AdImage");
        bodyGo.transform.SetParent(adGo.transform, false);
        RectTransform bodyRt = bodyGo.AddComponent<RectTransform>();
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(3f, 3f);
        bodyRt.offsetMax = new Vector2(-3f, -26f);

        RawImage rawImg = bodyGo.AddComponent<RawImage>();
        rawImg.texture = chosenTex;
        rawImg.color = Color.white;
        rawImg.raycastTarget = true;

        // Small [X] button in top-right corner
        GameObject closeGo = new GameObject("CloseButton");
        closeGo.transform.SetParent(headerGo.transform, false);
        RectTransform closeRt = closeGo.AddComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 0.5f);
        closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(1f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-3f, 0f);
        closeRt.sizeDelta = new Vector2(20f, 20f);

        Image closeImg = closeGo.AddComponent<Image>();
        closeImg.color = new Color(0.88f, 0.22f, 0.28f, 1f);
        closeImg.raycastTarget = true;

        Button closeBtn = closeGo.AddComponent<Button>();
        closeBtn.targetGraphic = closeImg;

        if (uiFont != null)
        {
            GameObject xGo = new GameObject("X");
            xGo.transform.SetParent(closeGo.transform, false);
            RectTransform xRt = xGo.AddComponent<RectTransform>();
            xRt.anchorMin = Vector2.zero;
            xRt.anchorMax = Vector2.one;
            xRt.offsetMin = Vector2.zero;
            xRt.offsetMax = Vector2.zero;

            TextMeshProUGUI xTmp = xGo.AddComponent<TextMeshProUGUI>();
            xTmp.font = uiFont;
            xTmp.text = "×";
            xTmp.fontSize = 17f;
            xTmp.color = Color.white;
            xTmp.alignment = TextAlignmentOptions.Center;
            xTmp.raycastTarget = false;
        }

        RectTransform captured = adRt;
        closeBtn.onClick.AddListener(() => CloseAd(captured));

        _activeAds.Add(adRt);
        adRt.SetAsLastSibling();
        return adRt;
    }

    public void CloseAd(RectTransform adRect)
    {
        if (adRect == null)
        {
            return;
        }

        _activeAds.Remove(adRect);
        Destroy(adRect.gameObject);
    }

    private static Texture2D BuildFallbackTexture()
    {
        const int w = 256;
        const int h = 180;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float v = y / (float)h;
                bool stripe = ((x + y) / 18) % 2 == 0;
                Color a = new Color(1.0f, 0.78f, 0.12f);
                Color b = new Color(0.95f, 0.28f, 0.42f);
                Color c = Color.Lerp(a, b, u * 0.7f + v * 0.3f);
                if (stripe) c = Color.Lerp(c, Color.white, 0.18f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }
}
