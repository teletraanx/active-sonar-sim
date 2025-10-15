using Unity.Hierarchy;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PingRing : MonoBehaviour
{
    public int segments = 128;
    public float width = 0.5f;

    float c; 
    float maxRange;
    float radius;
    Color baseColor;
    LineRenderer lr;

    public void Initialize(float speedOfSound, float maxRangeMeters, Color color)
    {
        c = speedOfSound;
        maxRange = maxRangeMeters;
        baseColor = color;

        lr = GetComponent<LineRenderer>();

        if (!lr.material) lr.material = new Material(Shader.Find("Sprites/Default"));

        lr.useWorldSpace = true;
        lr.positionCount = segments + 1;
        lr.loop = true;
        lr.widthMultiplier = width;

        UpdateCircle(0.01f);
        SetAlpha(color.a);
    }

    void Start()
    {
        
    }

    void Update()
    {
        radius += c * Time.deltaTime;
        float t = Mathf.Clamp01(radius / maxRange);
        SetAlpha(Mathf.Lerp(baseColor.a, 0f, t));
        UpdateCircle(radius);
        if (radius >= maxRange) Destroy(gameObject);
    }

    void UpdateCircle(float r)
    {
        float step = 2f * Mathf.PI / segments;
        Vector3 center = transform.position;
        for (int i = 0; i <= segments; i++)
        {
            float a = i * step;
            lr.SetPosition(i, new Vector3(center.x + r * Mathf.Cos(a), center.y, center.z + r * Mathf.Sin(a)));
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
