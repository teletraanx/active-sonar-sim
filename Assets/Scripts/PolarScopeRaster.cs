using UnityEngine;
using UnityEngine.UI;

public class PolarScopeRaster : MonoBehaviour
{
    [Header("Links")]
    public RawImage targetImage;            
    public PingEmitter emitter;             
    public Transform submarine;             
    public Renderer oceanPlaneRenderer;     

    public enum RangeScaleMode { PerBearing, GlobalFarthestCorner, FixedMaxRange }

    [Header("Grid")]
    public int bearingColumns = 360;        
    public int rangeBins = 256;        

    [Header("Range Scaling")]
    public RangeScaleMode scaleMode = RangeScaleMode.PerBearing;
    public float maxRangeMeters = 800f;     
    public bool usePerBearingRange = true; 

    [Header("Look")]
    public Gradient intensityGradient;      
    [Range(0f, 1f)] public float baseAlpha = 0.9f;
    [Range(0.01f, 0.99f)] public float persistencePerSecond = 0.9f;

    [Header("Background")]
    public bool drawBackground = true;
    public Color backgroundColor = new Color(0f, 0.08f, 0.02f, 0.4f);
    [Range(0f, 1f)] public float backgroundFloor = 0.25f;

    [Header("Sweep visual only")]
    public bool showSweep = true;
    public float rpm = 12f;
    [Range(1, 10)] public int sweepWidthColumns = 3;
    [Range(0f, 1f)] public float sweepGlowAlpha = 0.25f;
    public Color sweepColor = new Color(0f, 0.8f, 0.2f, 0.25f);

    [Header("Calibration UI only")]
    public float bearingOffsetDeg = 0f;
    public bool mirrorLeftRight = true;
    public bool mirrorUpDown = false;

    Texture2D tex;
    Color32[] pixels;
    float sweepBearingDeg;

    Vector3 planeMin;  
    Vector3 planeMax;  
    bool haveBounds;

    float globalMaxRangeMeters;

    void Awake()
    {
        if (intensityGradient == null || intensityGradient.colorKeys.Length == 0)
        {
            var g = new GradientColorKey[] {
                new GradientColorKey(new Color(0f, 0.15f, 0.05f), 0f),
                new GradientColorKey(new Color(0f, 1f, 0.25f),   1f),
            };
            var a = new GradientAlphaKey[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 1f),
            };
            intensityGradient = new Gradient();
            intensityGradient.SetKeys(g, a);
        }
    }

    void OnEnable() { EchoBus.EchoAdded += OnEchoAdded; }
    void OnDisable() { EchoBus.EchoAdded -= OnEchoAdded; }

    void Start()
    {
        if (emitter) maxRangeMeters = emitter.maxRangeMeters;

        UpdatePlaneBounds();

        tex = new Texture2D(bearingColumns, rangeBins, TextureFormat.RGBA32, false, false);
        tex.filterMode = FilterMode.Point;
        pixels = new Color32[bearingColumns * rangeBins];

        var bg = To32(backgroundColor);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;
        tex.SetPixels32(pixels);
        tex.Apply(false);

        if (targetImage)
        {
            targetImage.texture = tex;
            targetImage.color = Color.white;
            targetImage.raycastTarget = false;
        }
    }

    void Update()
    {
        UpdatePlaneBounds();

        if (scaleMode == RangeScaleMode.GlobalFarthestCorner && submarine && haveBounds)
            globalMaxRangeMeters = DistanceToFarthestCornerXZ(submarine.position, planeMin, planeMax);
        else
            globalMaxRangeMeters = maxRangeMeters;

        if (showSweep)
        {
            float degPerSec = 360f * rpm / 60f;
            sweepBearingDeg = (sweepBearingDeg + degPerSec * Time.deltaTime) % 360f;
        }

        float decay = Mathf.Pow(persistencePerSecond, Time.deltaTime);
        DecayAll(decay);

        if (showSweep)
            DrawSweepColumn(sweepBearingDeg, sweepWidthColumns, sweepColor, sweepGlowAlpha);

        tex.SetPixels32(pixels);
        tex.Apply(false);
    }

    void OnEchoAdded(EchoEvent e)
    {
        PlotEcho(e.range, e.bearingDeg, e.intensity);
    }

    void PlotEcho(float rangeMeters, float bearingDegWorld, float intensity)
    {
        if (tex == null) return;

        float maxR;
        switch (scaleMode)
        {
            case RangeScaleMode.PerBearing:
                if (usePerBearingRange && haveBounds && submarine)
                    maxR = Mathf.Max(0.001f, MaxRangeOnBearingXZ(submarine.position, bearingDegWorld, planeMin, planeMax));
                else
                    maxR = Mathf.Max(0.001f, maxRangeMeters);
                break;

            case RangeScaleMode.GlobalFarthestCorner:
                maxR = Mathf.Max(0.001f, globalMaxRangeMeters);
                break;

            default: 
                maxR = Mathf.Max(0.001f, maxRangeMeters);
                break;
        }

        float tRange = Mathf.Clamp01(rangeMeters / maxR);

        float uiBearing = CalibrateBearing(bearingDegWorld);

        int row = Mathf.Clamp(Mathf.RoundToInt(tRange * (rangeBins - 1)), 0, rangeBins - 1);
        int col = Mathf.Clamp(Mathf.RoundToInt(uiBearing / 360f * (bearingColumns - 1)), 0, bearingColumns - 1);

        Color c = intensityGradient.Evaluate(Mathf.Clamp01(intensity)); c.a = baseAlpha;

        SetPixelSafe(col, row, c);
        SetPixelSafe(col, row - 1, c);
        SetPixelSafe(col, row + 1, c);
        SetPixelSafe(col - 1, row, c);
        SetPixelSafe(col + 1, row, c);
        SetPixelSafe(col - 1, row - 1, c);
        SetPixelSafe(col + 1, row + 1, c);
        SetPixelSafe(col - 1, row + 1, c);
        SetPixelSafe(col + 1, row - 1, c);
    }

    float CalibrateBearing(float bearing)
    {
        float b = bearing % 360f; if (b < 0f) b += 360f;
        b = (b + bearingOffsetDeg) % 360f; if (b < 0f) b += 360f;
        if (mirrorLeftRight) b = (360f - b) % 360f; 
        if (mirrorUpDown) b = (540f - b) % 360f; 
        return b;
    }

    float MaxRangeOnBearingXZ(Vector3 p, float bearingDegWorld, Vector3 rectMin, Vector3 rectMax)
    {
        Vector2 p2 = new Vector2(p.x, p.z);
        Vector2 dir = BearingToDir(bearingDegWorld); 

        float tBest = float.PositiveInfinity;

        if (Mathf.Abs(dir.x) > 1e-6f)
        {
            float tx = (rectMin.x - p2.x) / dir.x;
            if (tx > 0f)
            {
                float z = p2.y + dir.y * tx;
                if (z >= rectMin.z - 1e-6f && z <= rectMax.z + 1e-6f)
                    tBest = Mathf.Min(tBest, tx);
            }

            tx = (rectMax.x - p2.x) / dir.x;
            if (tx > 0f)
            {
                float z = p2.y + dir.y * tx;
                if (z >= rectMin.z - 1e-6f && z <= rectMax.z + 1e-6f)
                    tBest = Mathf.Min(tBest, tx);
            }
        }

        if (Mathf.Abs(dir.y) > 1e-6f)
        {
            float tz = (rectMin.z - p2.y) / dir.y;
            if (tz > 0f)
            {
                float x = p2.x + dir.x * tz;
                if (x >= rectMin.x - 1e-6f && x <= rectMax.x + 1e-6f)
                    tBest = Mathf.Min(tBest, tz);
            }

            tz = (rectMax.z - p2.y) / dir.y;
            if (tz > 0f)
            {
                float x = p2.x + dir.x * tz;
                if (x >= rectMin.x - 1e-6f && x <= rectMax.x + 1e-6f)
                    tBest = Mathf.Min(tBest, tz);
            }
        }

        if (float.IsPositiveInfinity(tBest))
        {          
            return maxRangeMeters;
        }
        return tBest;
    }

    static Vector2 BearingToDir(float bearingDeg)
    {
        float rad = bearingDeg * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)).normalized;
    }

    void DecayAll(float decay)
    {
        byte floorR = (byte)Mathf.RoundToInt(backgroundColor.r * 255f * backgroundFloor);
        byte floorG = (byte)Mathf.RoundToInt(backgroundColor.g * 255f * backgroundFloor);
        byte floorB = (byte)Mathf.RoundToInt(backgroundColor.b * 255f * backgroundFloor);
        byte floorA = (byte)Mathf.RoundToInt(backgroundColor.a * 255f * backgroundFloor);

        for (int i = 0; i < pixels.Length; i++)
        {
            var p = pixels[i];
            p.r = LerpByte(p.r, floorR, decay);
            p.g = LerpByte(p.g, floorG, decay);
            p.b = LerpByte(p.b, floorB, decay);
            p.a = LerpByte(p.a, floorA, decay);
            pixels[i] = p;
        }
    }

    void DrawSweepColumn(float bearingDeg, int widthCols, Color sweepCol, float alpha)
    {
        int col = Mathf.RoundToInt(NormalizeDeg(bearingDeg) / 360f * (bearingColumns - 1));
        int half = Mathf.Max(0, widthCols / 2);
        var add = sweepCol; add.a = alpha;

        for (int dx = -half; dx <= half; dx++)
        {
            int c = Wrap(col + dx, bearingColumns);
            for (int row = 0; row < rangeBins; row++)
            {
                int idx = row * bearingColumns + c;
                pixels[idx] = AlphaOver(pixels[idx], add);
            }
        }
    }

    void UpdatePlaneBounds()
    {
        if (oceanPlaneRenderer)
        {
            var b = oceanPlaneRenderer.bounds;
            planeMin = b.min;
            planeMax = b.max;

            planeMin.y = planeMax.y = submarine ? submarine.position.y : b.center.y;
            haveBounds = true;
        }
        else haveBounds = false;
    }

    void SetPixelSafe(int col, int row, Color c)
    {
        if (col < 0 || col >= bearingColumns || row < 0 || row >= rangeBins) return;
        int idx = row * bearingColumns + col;
        pixels[idx] = AlphaOver(pixels[idx], c);
    }

    static float NormalizeDeg(float a) { a %= 360f; if (a < 0f) a += 360f; return a; }
    static int Wrap(int v, int n) { v %= n; if (v < 0) v += n; return v; }

    static Color32 To32(Color c)
    {
        return new Color32(
            (byte)Mathf.RoundToInt(c.r * 255f),
            (byte)Mathf.RoundToInt(c.g * 255f),
            (byte)Mathf.RoundToInt(c.b * 255f),
            (byte)Mathf.RoundToInt(c.a * 255f)
        );
    }

    static Color32 AlphaOver(Color32 under, Color over)
    {
        float aO = over.a;
        float aU = under.a / 255f;

        float outA = aO + aU * (1f - aO);
        if (outA <= 0.0001f) return new Color32(0, 0, 0, 0);

        float outR = (over.r * aO + (under.r / 255f) * aU * (1f - aO)) / outA;
        float outG = (over.g * aO + (under.g / 255f) * aU * (1f - aO)) / outA;
        float outB = (over.b * aO + (under.b / 255f) * aU * (1f - aO)) / outA;

        return new Color32(
            (byte)Mathf.Clamp(Mathf.RoundToInt(outR * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(outG * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(outB * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255)
        );
    }

    static byte LerpByte(byte from, byte to, float t)
    {
        return (byte)Mathf.RoundToInt(Mathf.Lerp(from, to, 1f - t));
    }

    float DistanceToFarthestCornerXZ(Vector3 p, Vector3 rectMin, Vector3 rectMax)
    {
        Vector2 p2 = new Vector2(p.x, p.z);
        Vector2 c1 = new Vector2(rectMin.x, rectMin.z);
        Vector2 c2 = new Vector2(rectMin.x, rectMax.z);
        Vector2 c3 = new Vector2(rectMax.x, rectMin.z);
        Vector2 c4 = new Vector2(rectMax.x, rectMax.z);
        float d1 = (c1 - p2).magnitude;
        float d2 = (c2 - p2).magnitude;
        float d3 = (c3 - p2).magnitude;
        float d4 = (c4 - p2).magnitude;
        return Mathf.Max(d1, d2, d3, d4);
    }
}
