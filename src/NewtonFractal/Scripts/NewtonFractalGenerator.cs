using Unity.Collections;
using UnityEngine;

public class NewtonFractalGenerator : MonoBehaviour
{
    [Header("Rotating 3D Cube")]
    [SerializeField] private Renderer cubeRenderer;
    [SerializeField] private Transform cubeTransform;
    [SerializeField] private Vector3 cubeRotationSpeed = new Vector3(15f, 24f, 8f);

    [Header("Fractal Animation")]
    [SerializeField] private int textureSize = 384;
    [SerializeField] private int maxIterations = 26;
    [SerializeField] private float zoomCycleSpeed = 0.35f;
    [SerializeField] private float scrollSpeed = 0.45f;

    // Roots of f(z) = z^3 - 1 = 0:
    // r0 = (1, 0), r1 = (-0.5, +sqrt(3)/2), r2 = (-0.5, -sqrt(3)/2)
    private const float Root1Y = 0.8660254f;

    // 6-fold self-similar fractal nexus (2*z^3 + 1 = 0 => z = -2^(-1/3))
    private static readonly Vector2 BoundaryAttractor = new Vector2(-0.7937005f, 0.0f);

    private Texture2D _fractalTexture;
    private Material _runtimeMaterial;
    private float _animTime;
    private Vector2 _currentCenter = BoundaryAttractor;
    private float _currentZoom = 0.55f;
    private float _currentAngle;

    public Texture2D FractalTexture => _fractalTexture;
    public float CurrentZoom => _currentZoom;
    public Vector2 CurrentCenter => _currentCenter;

    private void Awake()
    {
        if (cubeRenderer == null)
        {
            cubeRenderer = GetComponent<Renderer>();
        }
        if (cubeTransform == null)
        {
            cubeTransform = cubeRenderer != null ? cubeRenderer.transform : transform;
        }

        _fractalTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            name = "NewtonFractalRuntimeTex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            anisoLevel = 4
        };

        if (cubeRenderer != null && cubeRenderer.sharedMaterial != null)
        {
            _runtimeMaterial = new Material(cubeRenderer.sharedMaterial);
            _runtimeMaterial.mainTexture = _fractalTexture;
            if (_runtimeMaterial.HasProperty("_BaseMap"))
            {
                _runtimeMaterial.SetTexture("_BaseMap", _fractalTexture);
            }
            if (_runtimeMaterial.HasProperty("_EmissionMap"))
            {
                _runtimeMaterial.SetTexture("_EmissionMap", _fractalTexture);
            }
            cubeRenderer.sharedMaterial = _runtimeMaterial;
        }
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
        _animTime += Time.deltaTime;

        float zoomPhase = 0.5f - 0.5f * Mathf.Cos(_animTime * zoomCycleSpeed);
        _currentZoom = 0.45f * Mathf.Pow(1000f, zoomPhase);

        float viewSpan = 1f / _currentZoom;
        float scrollX = BoundaryAttractor.x + Mathf.Cos(_animTime * scrollSpeed) * (viewSpan * 0.24f);
        float scrollY = BoundaryAttractor.y + Mathf.Sin(_animTime * scrollSpeed * 1.35f) * (viewSpan * 0.20f);
        _currentCenter = new Vector2(scrollX, scrollY);
        _currentAngle = _animTime * 0.18f;

        if (cubeTransform != null)
        {
            cubeTransform.Rotate(cubeRotationSpeed * Time.deltaTime, Space.World);
        }

        RenderFractalFrame();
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
        const float logEps = -8.804875f;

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
                    float d0 = dx0 * dx0 + zy * zy;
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

                    float x2 = zx * zx;
                    float y2 = zy * zy;
                    float r2 = x2 + y2;
                    if (r2 < 1e-12f)
                    {
                        break;
                    }

                    float z2x = x2 - y2;
                    float z2y = 2f * zx * zy;
                    float numX = 2f * zx * (x2 - 3f * y2) + 1f;
                    float numY = 2f * zy * (3f * x2 - y2);

                    float invDenom = 1f / (3f * r2 * r2);
                    zx = (numX * z2x + numY * z2y) * invDenom;
                    zy = (numY * z2x - numX * z2y) * invDenom;
                }

                if (rootIndex < 0)
                {
                    pixels[rowOffset + x] = ridge;
                }
                else
                {
                    Color baseRootColor = rootIndex == 0 ? root0 : (rootIndex == 1 ? root1 : root2);
                    float safeDist = Mathf.Max(distSq, 1e-12f);
                    float frac = Mathf.Clamp01(Mathf.Log(Mathf.Log(safeDist) / logEps) / 1.0986123f);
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
