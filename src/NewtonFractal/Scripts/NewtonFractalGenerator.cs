using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NewtonFractalGenerator : MonoBehaviour
{
    [Header("3D Target Surfaces")]
    [SerializeField] private Renderer plateRenderer;
    [SerializeField] private Renderer cubeRenderer;
    [SerializeField] private GameObject plateContainer;
    [SerializeField] private GameObject cubeContainer;

    [Header("Fractal Settings")]
    [SerializeField] private int textureSize = 256;
    [SerializeField] private int maxIterations = 28;
    [SerializeField] private float zoomCycleSpeed = 0.35f;
    [SerializeField] private float scrollSpeed = 0.45f;

    [Header("UI Controls")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI modeButtonText;
    [SerializeField] private TextMeshProUGUI shapeButtonText;
    [SerializeField] private Button toggleAnimButton;
    [SerializeField] private Button toggleShapeButton;
    [SerializeField] private Button resetButton;

    // Roots of f(z) = z^3 - 1 = 0:
    // r0 = (1, 0), r1 = (-0.5, +sqrt(3)/2), r2 = (-0.5, -sqrt(3)/2)
    private const float Root1Y = 0.8660254f;

    // Self-similar fractal boundary point on the negative real axis (2*z^3 + 1 = 0 => z = -2^(-1/3))
    private static readonly Vector2 BoundaryAttractor = new Vector2(-0.7937005f, 0.0f);

    private Texture2D _fractalTexture;
    private Material _runtimeMaterial;
    private bool _autoAnimate = true;
    private bool _showCubeMode;
    private float _animTime;

    private Vector2 _currentCenter = BoundaryAttractor;
    private float _currentZoom = 0.55f;
    private float _currentAngle;

    public Texture2D FractalTexture => _fractalTexture;
    public float CurrentZoom => _currentZoom;
    public Vector2 CurrentCenter => _currentCenter;

    private void Awake()
    {
        _fractalTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            name = "NewtonFractalRuntimeTex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        if (plateRenderer != null && plateRenderer.sharedMaterial != null)
        {
            _runtimeMaterial = new Material(plateRenderer.sharedMaterial);
            _runtimeMaterial.mainTexture = _fractalTexture;
            if (_runtimeMaterial.HasProperty("_BaseMap"))
            {
                _runtimeMaterial.SetTexture("_BaseMap", _fractalTexture);
            }
            plateRenderer.sharedMaterial = _runtimeMaterial;
        }

        if (cubeRenderer != null && _runtimeMaterial != null)
        {
            cubeRenderer.sharedMaterial = _runtimeMaterial;
        }

        if (toggleAnimButton != null)
        {
            toggleAnimButton.onClick.RemoveAllListeners();
            toggleAnimButton.onClick.AddListener(ToggleAutoAnimate);
        }

        if (toggleShapeButton != null)
        {
            toggleShapeButton.onClick.RemoveAllListeners();
            toggleShapeButton.onClick.AddListener(ToggleShapeMode);
        }

        if (resetButton != null)
        {
            resetButton.onClick.RemoveAllListeners();
            resetButton.onClick.AddListener(ResetView);
        }

        ApplyShapeVisibility();
        UpdateButtonLabels();
    }

    private void Start()
    {
        RenderFractalFrame();
    }

    private void OnDestroy()
    {
        if (_fractalTexture != null)
        {
            Destroy(_fractalTexture);
        }
        if (_runtimeMaterial != null)
        {
            Destroy(_runtimeMaterial);
        }
    }

    private void Update()
    {
        HandleManualInput();

        if (_autoAnimate)
        {
            _animTime += Time.deltaTime;

            // Smooth infinite-feel zoom cycle (0.45x <-> 450x) + viewport-proportional scrolling around the 6-fold fractal nexus
            float zoomPhase = 0.5f - 0.5f * Mathf.Cos(_animTime * zoomCycleSpeed);
            _currentZoom = 0.45f * Mathf.Pow(1000f, zoomPhase);

            float viewSpan = 1f / _currentZoom;
            float scrollX = BoundaryAttractor.x + Mathf.Cos(_animTime * scrollSpeed) * (viewSpan * 0.24f);
            float scrollY = BoundaryAttractor.y + Mathf.Sin(_animTime * scrollSpeed * 1.35f) * (viewSpan * 0.20f);
            _currentCenter = new Vector2(scrollX, scrollY);
            _currentAngle = _animTime * 0.18f;
        }

        if (_showCubeMode && cubeContainer != null)
        {
            cubeContainer.transform.Rotate(new Vector3(16f, 26f, 9f) * Time.deltaTime, Space.World);
        }

        RenderFractalFrame();
        UpdateStatusHud();
    }

    private void HandleManualInput()
    {
        if (Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                _autoAnimate = false;
                UpdateButtonLabels();
                float factor = scrollY > 0f ? 1.15f : (1f / 1.15f);
                _currentZoom = Mathf.Clamp(_currentZoom * factor, 0.25f, 2500f);
            }

            if (Mouse.current.rightButton.isPressed)
            {
                _autoAnimate = false;
                UpdateButtonLabels();
                Vector2 delta = Mouse.current.delta.ReadValue();
                float worldPerPixel = 1f / (textureSize * _currentZoom * 0.5f);
                _currentCenter -= delta * worldPerPixel;
            }
        }
    }

    public void ToggleAutoAnimate()
    {
        _autoAnimate = !_autoAnimate;
        UpdateButtonLabels();
    }

    public void ToggleShapeMode()
    {
        _showCubeMode = !_showCubeMode;
        ApplyShapeVisibility();
        UpdateButtonLabels();
    }

    public void ResetView()
    {
        _animTime = 0f;
        _currentCenter = BoundaryAttractor;
        _currentZoom = 0.55f;
        _currentAngle = 0f;
        _autoAnimate = true;
        UpdateButtonLabels();
    }

    private void ApplyShapeVisibility()
    {
        if (plateContainer != null)
        {
            plateContainer.SetActive(!_showCubeMode);
        }
        if (cubeContainer != null)
        {
            cubeContainer.SetActive(_showCubeMode);
        }
    }

    private void UpdateButtonLabels()
    {
        if (modeButtonText != null)
        {
            modeButtonText.text = _autoAnimate ? "АНИМАЦИЯ: ВКЛ" : "АНИМАЦИЯ: ПАУЗА";
        }
        if (shapeButtonText != null)
        {
            shapeButtonText.text = _showCubeMode ? "ФОРМА: 3D КУБ" : "ФОРМА: ПЛИТА";
        }
    }

    private void UpdateStatusHud()
    {
        if (statusText != null)
        {
            statusText.text =
                $"ФРАКТАЛ НЬЮТОНА  f(z) = z³ − 1   |   ЗУМ: ×{_currentZoom:F1}   |   ЦЕНТР: ({_currentCenter.x:F3}, {_currentCenter.y:F3})";
        }
    }

    public void RenderFractalFrame()
    {
        NativeArray<Color32> pixels = _fractalTexture.GetRawTextureData<Color32>();

        int size = textureSize;
        float invSize = 1f / (size - 1);
        float span = 1f / _currentZoom;
        float cosA = Mathf.Cos(_currentAngle);
        float sinA = Mathf.Sin(_currentAngle);

        const float epsSq = 0.00015f;
        const float logEps = -8.804875f; // ln(0.00015)

        Color root0 = NewtonFractalPalette.Root0Cyan;
        Color root1 = NewtonFractalPalette.Root1Magenta;
        Color root2 = NewtonFractalPalette.Root2Gold;
        Color ridge = NewtonFractalPalette.RidgeDeep;

        for (int y = 0; y < size; y++)
        {
            float ny = (y * invSize - 0.5f) * span;
            int rowOffset = y * size;

            for (int x = 0; x < size; x++)
            {
                float nx = (x * invSize - 0.5f) * span;

                float zx = _currentCenter.x + (nx * cosA - ny * sinA);
                float zy = _currentCenter.y + (nx * sinA + ny * cosA);

                int rootIndex = -1;
                int iter = 0;
                float distSq = 1f;

                for (; iter < maxIterations; iter++)
                {
                    float dx0 = zx - 1f;
                    float dy0 = zy;
                    float d0 = dx0 * dx0 + dy0 * dy0;
                    if (d0 < epsSq)
                    {
                        rootIndex = 0;
                        distSq = d0;
                        break;
                    }

                    float dx1 = zx + 0.5f;
                    float dy1 = zy - Root1Y;
                    float d1 = dx1 * dx1 + dy1 * dy1;
                    if (d1 < epsSq)
                    {
                        rootIndex = 1;
                        distSq = d1;
                        break;
                    }

                    float dy2 = zy + Root1Y;
                    float d2 = dx1 * dx1 + dy2 * dy2;
                    if (d2 < epsSq)
                    {
                        rootIndex = 2;
                        distSq = d2;
                        break;
                    }

                    // Newton step for f(z) = z^3 - 1:
                    // z_{n+1} = (2 * z^3 + 1) / (3 * z^2)
                    float x2 = zx * zx;
                    float y2 = zy * zy;
                    float r2 = x2 + y2;
                    if (r2 < 1e-12f)
                    {
                        break;
                    }

                    // z^2 = (x2 - y2) + i*(2*zx*zy)
                    float z2x = x2 - y2;
                    float z2y = 2f * zx * zy;

                    // z^3 = zx*(x2 - 3*y2) + i*zy*(3*x2 - y2)
                    float numX = 2f * zx * (x2 - 3f * y2) + 1f;
                    float numY = 2f * zy * (3f * x2 - y2);

                    float invDenom = 1f / (3f * r2 * r2);
                    zx = (numX * z2x + numY * z2y) * invDenom;
                    zy = (numY * z2x - numX * z2y) * invDenom;
                }

                Color baseRootColor;
                if (rootIndex == 0) baseRootColor = root0;
                else if (rootIndex == 1) baseRootColor = root1;
                else if (rootIndex == 2) baseRootColor = root2;
                else baseRootColor = ridge;

                if (rootIndex < 0)
                {
                    pixels[rowOffset + x] = ridge;
                }
                else
                {
                    float safeDist = Mathf.Max(distSq, 1e-12f);
                    float frac = Mathf.Clamp01(Mathf.Log(Mathf.Log(safeDist) / logEps) / 1.0986123f); // ln(3)
                    float smoothIter = Mathf.Max(0f, iter - frac);
                    float shade = 1f / (1f + 0.14f * smoothIter);
                    float highlight = 0.22f * Mathf.Sin(smoothIter * 0.85f);

                    Color finalColor = Color.Lerp(ridge, baseRootColor, Mathf.Clamp01(shade + highlight * 0.35f));
                    if (highlight > 0f)
                    {
                        finalColor = Color.Lerp(finalColor, Color.white, highlight * shade * 0.55f);
                    }

                    pixels[rowOffset + x] = finalColor;
                }
            }
        }

        _fractalTexture.Apply(false, false);
    }
}
