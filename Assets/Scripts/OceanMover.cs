using UnityEngine;

public class OceanMover : MonoBehaviour
{
    [Header("Motion")]
    public float speedMin = 0.2f;
    public float speedMax = 1.5f;
    [Range(0f, 1f)] public float aimRandomness = 0.7f;

    [Header("Visual")]
    public Transform visualRoot;
    public bool faceMovement = true;
    [Range(0f, 1f)] public float faceSmooth = 0.2f;

    public enum ForwardAxis { PlusZ, PlusX, MinusZ, MinusX }
    public ForwardAxis forwardAxis = ForwardAxis.PlusZ;

    public float extraYawDegrees = 0f;

    [Header("Despawn")]
    public float despawnBuffer = 2f;

    [Header("Fallback")]
    public bool rotateRootToo = false;

    private Vector3 planeCenter;
    private Vector2 planeSize;
    private float inset;

    private Vector3 vel;
    private float fixedY;
    private Vector3 aimPoint;
    private Rigidbody rb;
    private Vector3 lastPos;

    Quaternion AxisCorrection()
    {
        Vector3 localForward =
            forwardAxis == ForwardAxis.PlusZ ? Vector3.forward :
            forwardAxis == ForwardAxis.PlusX ? Vector3.right :
            forwardAxis == ForwardAxis.MinusZ ? -Vector3.forward :
                                                -Vector3.right;

        Quaternion zToLocalForward = Quaternion.FromToRotation(Vector3.forward, localForward);
        return zToLocalForward * Quaternion.Euler(0f, extraYawDegrees, 0f);
    }

    public void InitXZ(Vector3 center, Vector2 size, float spawnMargin)
    {
        AutoAssignVisualRootIfMissing();

        planeCenter = center;
        planeSize = size;
        inset = Mathf.Max(0f, spawnMargin);

        rb = GetComponent<Rigidbody>();
        if (rb)
        {
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.isKinematic = true;
        }

        fixedY = transform.position.y;
        transform.position = new Vector3(transform.position.x, fixedY, transform.position.z);

        float halfX = Mathf.Max(0f, planeSize.x * 0.5f - inset);
        float halfZ = Mathf.Max(0f, planeSize.y * 0.5f - inset);
        Vector3 randomInterior = new Vector3(
            Random.Range(-halfX, halfX), 0f, Random.Range(-halfZ, halfZ)
        ) + planeCenter;

        aimPoint = Vector3.Lerp(planeCenter, randomInterior, Mathf.Clamp01(aimRandomness));
        aimPoint.y = fixedY;

        Vector3 dir = aimPoint - transform.position; dir.y = 0f;
        dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;

        float speed = Random.Range(speedMin, speedMax);
        vel = dir * speed;

        if (faceMovement && vel.sqrMagnitude > 1e-8f)
        {
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up) * AxisCorrection();
            if (visualRoot) visualRoot.rotation = look;
            if (rotateRootToo) transform.rotation = look;
        }

        lastPos = transform.position;
    }

    void Update()
    {
        AutoAssignVisualRootIfMissing();

        if (Mathf.Abs(transform.position.y - fixedY) > 0.0001f)
            transform.position = new Vector3(transform.position.x, fixedY, transform.position.z);

        Vector3 next = transform.position + vel * Time.deltaTime;
        if (rb && rb.isKinematic) rb.MovePosition(next);
        else transform.position = next;

        if (faceMovement)
        {
            Vector3 delta = transform.position - lastPos; delta.y = 0f;
            Vector3 aim = (delta.sqrMagnitude > 1e-6f) ? delta : vel;

            if (aim.sqrMagnitude > 1e-8f)
            {
                Quaternion look = Quaternion.LookRotation(aim.normalized, Vector3.up) * AxisCorrection();

                if (visualRoot)
                    visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, look, faceSmooth);
                if (rotateRootToo)
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, faceSmooth);
            }
        }

        lastPos = transform.position;

        if (IsOutsideBounds(transform.position))
            Destroy(gameObject);
    }

    bool IsOutsideBounds(Vector3 p)
    {
        float halfX = planeSize.x * 0.5f + despawnBuffer;
        float halfZ = planeSize.y * 0.5f + despawnBuffer;
        float dx = p.x - planeCenter.x;
        float dz = p.z - planeCenter.z;
        return (Mathf.Abs(dx) > halfX) || (Mathf.Abs(dz) > halfZ);
    }

    public void Retarget()
    {
        float halfX = Mathf.Max(0f, planeSize.x * 0.5f - inset);
        float halfZ = Mathf.Max(0f, planeSize.y * 0.5f - inset);
        Vector3 randomInterior = new Vector3(
            Random.Range(-halfX, halfX), 0f, Random.Range(-halfZ, halfZ)
        ) + planeCenter;

        aimPoint = Vector3.Lerp(planeCenter, randomInterior, Mathf.Clamp01(aimRandomness));
        aimPoint.y = fixedY;

        Vector3 dir = aimPoint - transform.position; dir.y = 0f;
        dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;

        float speed = Mathf.Clamp(vel.magnitude, speedMin, speedMax);
        vel = dir * speed;
    }

    //Debug gizmo
    void OnDrawGizmosSelected()
    {
        if (!visualRoot) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(visualRoot.position, visualRoot.position + visualRoot.forward * 2f);
    }

    void AutoAssignVisualRootIfMissing()
    {
        if (visualRoot) return;
        var rend = GetComponentInChildren<Renderer>();
        if (rend) visualRoot = rend.transform;
    }
}
