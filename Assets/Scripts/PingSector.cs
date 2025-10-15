using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PingSector : MonoBehaviour
{
    [Header("Look")]
    public int segments = 64;          
    public float lineWidth = 0.5f;

    float c;                           //speed of sound
    float maxRange;                    //meters
    float radius;                      
    float halfAngleRad;                
    Color baseColor;

    LineRenderer lr;

    public void Initialize(float speedOfSound, float maxRangeMeters, float bearingDeg, float sectorWidthDeg, Color color)
    {
        c = speedOfSound;
        maxRange = Mathf.Max(0.01f, maxRangeMeters);
        halfAngleRad = Mathf.Deg2Rad * Mathf.Clamp(sectorWidthDeg * 0.5f, 0.5f, 89f);
        baseColor = color;

        transform.rotation = Quaternion.Euler(0f, bearingDeg, 0f);

        lr = GetComponent<LineRenderer>();
        if (!lr.material) lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.positionCount = segments + 1;
        lr.widthMultiplier = lineWidth;
        lr.loop = false;
        lr.useWorldSpace = true;

        radius = 0.01f;
        UpdateWedge();
        SetAlpha(baseColor.a);
    }

    void Update()
    {
        radius += c * Time.deltaTime;
        float t = Mathf.Clamp01(radius / maxRange);

        SetAlpha(Mathf.Lerp(baseColor.a, 0f, t));

        UpdateWedge();

        if (radius >= maxRange)
            Destroy(gameObject);
    }

    void UpdateWedge()
    {
        Vector3 center = transform.position;

        Vector3 fwd = transform.forward;
        Vector3 right = transform.right;

        float start = -halfAngleRad;
        float step = (2f * halfAngleRad) / segments;

        for (int i = 0; i <= segments; i++)
        {
            float a = start + i * step;
            float sa = Mathf.Sin(a);
            float ca = Mathf.Cos(a);

            Vector3 p = center + right * (radius * sa) + fwd * (radius * ca);
            lr.SetPosition(i, p);
        }
    }

    void SetAlpha(float a)
    {
        var c0 = baseColor;
        c0.a = a;
        lr.startColor = c0;
        lr.endColor = c0;
    }
}
