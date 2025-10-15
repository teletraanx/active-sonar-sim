using UnityEngine;
using System.Collections;

public class PingEmitter : MonoBehaviour
{
    [Header("Visual Toggles")]
    public bool showTransmitVisuals = false;   
    public bool showReturnArcs = false;    

    [Header("Beam/Sweep")]
    public float sweepRPM = 12f;
    [Range(1f, 45f)] public float beamHalfAngleDeg = 10f;
    public float CurrentBearingDeg { get; private set; }

    [Header("Acoustics")]
    public float speedOfSound = 1500f;     
    public float maxRangeMeters = 800f;    
    public float pingInterval = 2.5f;      

    [Header("Timing")]
    public EchoDelayMode echoDelayMode = EchoDelayMode.TwoWay;
    public enum EchoDelayMode { TwoWay, OneWay, Instant, Scaled }

    public float echoDelayScale = 1f;

    [Header("Visuals")]
    public GameObject pingRingPrefab;     
    public Color pingRingColor = new(0f, 1f, 0.2f, 0.35f);

    public GameObject pingSectorPrefab;    
    [Range(4, 90)] public float txSectorThicknessDeg = 20f; 

    public GameObject returnArcPrefab;     
    public Color returnArcColor = new(0f, 1f, 0.2f, 0.35f);
    [Range(2f, 15f)] public float arcWidthDeg = 6f;

    [Header("Detection Model")]
    [Range(0f, 1f)] public float noiseFloor = 0.25f;
    [Range(1f, 4f)] public float rangeFalloffPower = 2f;
    public float falseAlarmRatePerPing = 0.3f;

    [Header("Debug/Consistency")]
    public bool alwaysDetect = false;
    public bool linkTruthToDetections = true;
    public bool showFalseAlarmArcs = false;

    float timer;

    void Update()
    {
        float degPerSec = 360f * sweepRPM / 60f;
        CurrentBearingDeg = (CurrentBearingDeg + degPerSec * Time.deltaTime) % 360f;

        timer += Time.deltaTime;
        if (timer >= pingInterval)
        {
            timer = 0f;
            FirePing();
        }
    }

    void FirePing()
    {
        FindFirstObjectByType<SweepLineWorld>()?.Pulse();

        Vector3 origin = transform.position;

        if (showTransmitVisuals)
        {
            if (pingSectorPrefab)
            {
                var go = Instantiate(pingSectorPrefab, origin, Quaternion.identity);
                var sector = go.GetComponent<PingSector>(); 
                if (sector)
                    sector.Initialize(speedOfSound, maxRangeMeters, CurrentBearingDeg, txSectorThicknessDeg, pingRingColor);
                else
                    go.transform.rotation = Quaternion.Euler(0f, CurrentBearingDeg, 0f);
            }
            else if (pingRingPrefab)
            {
                var ringGO = Instantiate(pingRingPrefab, origin, Quaternion.identity);
                ringGO.GetComponent<PingRing>()?.Initialize(speedOfSound, maxRangeMeters, pingRingColor);
            }
        }

        var targets = FindObjectsByType<TargetController>(FindObjectsSortMode.None);
        foreach (var t in targets)
        {
            Vector3 rel3 = t.transform.position - origin;
            Vector2 rel = new Vector2(rel3.x, rel3.z);
            float d = rel.magnitude;
            if (d > maxRangeMeters) continue;

            float bearingToTarget = Mathf.Atan2(rel.x, rel.y) * Mathf.Rad2Deg;
            if (bearingToTarget < 0) bearingToTarget += 360f;

            float delta = Mathf.Abs(Mathf.DeltaAngle(CurrentBearingDeg, bearingToTarget));
            if (delta > beamHalfAngleDeg) continue;

            float pd = ComputePd(d, t.sensorReflectivity);
            bool willDetect = alwaysDetect || (Random.value <= pd);

            if (showReturnArcs && returnArcPrefab && (!linkTruthToDetections || willDetect))
            {
                StartCoroutine(SpawnReturnArcAfter(d / speedOfSound, d, bearingToTarget, t.transform.position));
            }

            if (willDetect)
            {
                float intensity = Mathf.Clamp01(pd + Random.Range(-0.1f, 0.1f));
                float delay = ComputeEchoDelaySeconds(d);
                StartCoroutine(EnqueueEchoAfter(delay, d, bearingToTarget, intensity));
            }
        }

        int fa = SamplePoisson(falseAlarmRatePerPing);
        for (int i = 0; i < fa; i++)
        {
            float b = (CurrentBearingDeg + Random.Range(-beamHalfAngleDeg, beamHalfAngleDeg) + 360f) % 360f;
            float r = Random.Range(0.05f * maxRangeMeters, maxRangeMeters);

            Vector3 dir = BearingToDir(b);
            Vector3 fakeScattererPos = origin + dir * r;

            if (showFalseAlarmArcs && showReturnArcs && returnArcPrefab)
            {
                StartCoroutine(SpawnReturnArcAfter(r / speedOfSound, r, b, fakeScattererPos));
            }

            float intensityFA = Random.Range(0.4f, 0.8f);
            float delayFA = ComputeEchoDelaySeconds(r);
            StartCoroutine(EnqueueEchoAfter(delayFA, r, b, intensityFA));
        }
    }

    float ComputeEchoDelaySeconds(float distanceMeters)
    {
        float c = Mathf.Max(0.001f, speedOfSound);
        switch (echoDelayMode)
        {
            case EchoDelayMode.Instant: return 0f;
            case EchoDelayMode.OneWay: return distanceMeters / c;
            case EchoDelayMode.Scaled: return Mathf.Max(0f, 2f * distanceMeters / c * Mathf.Max(0f, echoDelayScale));
            case EchoDelayMode.TwoWay:
            default: return 2f * distanceMeters / c;
        }
    }

    float ComputePd(float d, float reflectivity)
    {
        float falloff = Mathf.Pow(1f - Mathf.Clamp01(d / maxRangeMeters), rangeFalloffPower);
        float snr = Mathf.Clamp01(reflectivity * falloff);
        return Mathf.Clamp01(snr * (1f - noiseFloor));
    }

    IEnumerator SpawnReturnArcAfter(float delayToHit, float distance, float bearingDeg, Vector3 arcStartPos)
    {
        yield return new WaitForSeconds(delayToHit);
        var go = Instantiate(returnArcPrefab, arcStartPos, Quaternion.identity);
        go.GetComponent<ReturnArc>()?.Initialize(speedOfSound, distance, bearingDeg, arcWidthDeg, returnArcColor, transform);
    }

    IEnumerator EnqueueEchoAfter(float delayToEcho, float range, float bearingDeg, float intensity)
    {
        yield return new WaitForSeconds(delayToEcho);
        EchoBus.Enqueue(new EchoEvent(range, bearingDeg, intensity, Time.time));
    }

    int SamplePoisson(float lambda)
    {
        if (lambda <= 0f) return 0;
        int k = 0; float p = 1f, L = Mathf.Exp(-lambda);
        do { k++; p *= Random.value; } while (p > L);
        return k - 1;
    }

    Vector3 BearingToDir(float bearingDeg)
    {
        float rad = bearingDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)).normalized;
    }
}
