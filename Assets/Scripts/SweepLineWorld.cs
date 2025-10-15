using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class SweepLineWorld : MonoBehaviour
{
    [Header("Links")]
    public PingEmitter emitter;            
    public Transform submarine;          

    [Header("Geometry")]
    public float lineLengthMeters = 800f;  
    public float baseLineWidth = 0.15f;
    public float yOffset = 0.0f;   

    [Header("Color / Glow")]
    public Color baseColor = new Color(0f, 0.95f, 0.2f, 0.9f); 
    [Range(0f, 1f)] public float tailAlpha = 0.35f;                

    [Header("Pulse (radar-style)")]
    public bool enablePulse = true;
    public bool autoPulseFromEmitter = true;
    [Min(0.05f)] public float pulseDuration = 0.35f;
    [Range(0f, 2f)] public float pulseWidthBoost = 0.8f;
    [Range(0f, 2f)] public float pulseAlphaBoost = 0.6f;
    public AnimationCurve pulseCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

    LineRenderer lr;
    float pulseT = -1f;          
    float nextAutoPulseTime = -1f;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        if (!lr.material) lr.material = new Material(Shader.Find("Unlit/Color"));
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.numCapVertices = 4; 
        lr.textureMode = LineTextureMode.Stretch;

        lr.widthMultiplier = baseLineWidth;
        ApplyGradient(1f); 
    }

    void OnEnable()
    {
        if (autoPulseFromEmitter && emitter)
            nextAutoPulseTime = Time.time + Mathf.Max(0.05f, emitter.pingInterval);
    }

    void LateUpdate()
    {
        if (!emitter || !submarine) return;

        float rad = emitter.CurrentBearingDeg * Mathf.Deg2Rad; 
        Vector3 dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        Vector3 origin = submarine.position + new Vector3(0f, yOffset, 0f);
        Vector3 tip = origin + dir * Mathf.Max(0.1f, lineLengthMeters);

        lr.SetPosition(0, origin);
        lr.SetPosition(1, tip);

        if (enablePulse && autoPulseFromEmitter && emitter && Time.time >= nextAutoPulseTime)
        {
            Pulse(); 
            nextAutoPulseTime = Time.time + Mathf.Max(0.05f, emitter.pingInterval);
        }

        float alphaMul = 1f;
        float widthMul = 1f;

        if (enablePulse && pulseT >= 0f)
        {
            pulseT += Time.deltaTime;
            float u = Mathf.Clamp01(pulseT / Mathf.Max(0.0001f, pulseDuration));
            float k = pulseCurve.Evaluate(u); 

            alphaMul = 1f + pulseAlphaBoost * k;
            widthMul = 1f + pulseWidthBoost * k;

            if (pulseT >= pulseDuration) pulseT = -1f; 
        }

        lr.widthMultiplier = baseLineWidth * widthMul;
        ApplyGradient(alphaMul);
    }

    public void Pulse()
    {
        pulseT = 0f;
    }

    void ApplyGradient(float alphaMultiplier)
    {
        alphaMultiplier = Mathf.Max(0f, alphaMultiplier);

        Color head = baseColor;
        Color tail = baseColor;
        head.a *= alphaMultiplier;
        tail.a *= tailAlpha * alphaMultiplier;

        var g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(head, 0f),
                new GradientColorKey(tail, 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(head.a, 0f),
                new GradientAlphaKey(tail.a, 1f)
            }
        );
        lr.colorGradient = g;

        if (lr.material) lr.material.color = head;
    }

    public void SetLength(float meters) => lineLengthMeters = Mathf.Max(0.1f, meters);
}
