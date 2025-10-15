using UnityEngine;

//Arc that starts at the target and travels back toward the submarine
[RequireComponent(typeof(LineRenderer))]
public class ReturnArc : MonoBehaviour
{
    public int segments = 48;
    public float width = 0.5f;

    float c;               //speed of sound
    float distance;       
    float traveled;        
    float arcWidthDeg;
    Color baseColor;
    LineRenderer lr;
    Transform sub;

    Vector3 startPos;
    Vector3 dir;           //direction toward sub

    public void Initialize(float speedOfSound, float startR, float bearingDeg, float arcWidth, Color color, Transform submarine)
    {
        c = speedOfSound;
        distance = startR;
        arcWidthDeg = arcWidth;
        baseColor = color;
        sub = submarine;

        startPos = transform.position;
        dir = (sub.position - startPos).normalized;

        lr = GetComponent<LineRenderer>();
        if (!lr.material) lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.useWorldSpace = true;
        lr.positionCount = segments + 1;
        lr.widthMultiplier = width;

        UpdateArc(distance);
        SetAlpha(color.a);
    }

    void Update()
    {
        traveled += c * Time.deltaTime;

        float r = traveled;

        if (r >= distance)
        {
            Destroy(gameObject);
            return;
        }

        float t = Mathf.Clamp01(r / distance); 
        lr.widthMultiplier = Mathf.Lerp(0.25f, 1.2f, t);         
        SetAlpha(Mathf.Lerp(0.35f * baseColor.a, baseColor.a, t)); 

        UpdateArc(r);
    }

    void UpdateArc(float r)
    {
        float half = arcWidthDeg * 0.5f * Mathf.Deg2Rad;
        float step = (2f * half) / segments;

        Vector3 center = startPos;

        Vector3 fwd = (sub.position - startPos).normalized;      
        Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized; 

        for (int i = 0; i <= segments; i++)
        {
            float a = -half + i * step;
            float sa = Mathf.Sin(a);
            float ca = Mathf.Cos(a);

            Vector3 p = center + right * (r * sa) + fwd * (r * ca);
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
