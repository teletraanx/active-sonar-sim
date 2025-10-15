using UnityEngine;

public class OceanSpawner : MonoBehaviour
{
    [Header("Spawn Setup")]
    public GameObject[] spawnPrefabs;
    [Min(0.1f)] public float spawnInterval = 10f;
    [SerializeField] private Renderer planeRenderer;

    [Header("Inset from edges")]
    public float spawnMargin = 0f;

    [Header("Timing")]
    public float initialSpawnDelay = 0f;
    public bool randomizeInitialDelay = false;

    private float timer;
    private Vector2 planeSize;   
    private Vector3 planeCenter; 
    private float planeY;       

    void Awake()
    {
        if (!planeRenderer)
        {
            Debug.LogError("OceanSpawner: planeRenderer not set. Assign plane's Renderer in the Inspector.");
            enabled = false;
            return;
        }
    }

    void Start()
    {
        var b = planeRenderer.bounds;
        planeSize = new Vector2(b.size.x, b.size.z);
        planeCenter = b.center;
        planeY = b.center.y; 

        timer = randomizeInitialDelay ? Random.Range(0f, spawnInterval) : -initialSpawnDelay;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            SpawnObject();
        }
    }

    void SpawnObject()
    {
        if (spawnPrefabs == null || spawnPrefabs.Length == 0) return;

        var prefab = spawnPrefabs[Random.Range(0, spawnPrefabs.Length)];

        float halfX = Mathf.Max(0f, planeSize.x * 0.5f - spawnMargin);
        float halfZ = Mathf.Max(0f, planeSize.y * 0.5f - spawnMargin);

        int edge = Random.Range(0, 4);
        Vector3 pos;

        switch (edge)
        {
            case 0: 
                pos = new Vector3(Random.Range(-halfX, halfX), planeY, halfZ) + planeCenter;
                break;
            case 1: 
                pos = new Vector3(Random.Range(-halfX, halfX), planeY, -halfZ) + planeCenter;
                break;
            case 2: 
                pos = new Vector3(-halfX, planeY, Random.Range(-halfZ, halfZ)) + planeCenter;
                break;
            default: 
                pos = new Vector3(halfX, planeY, Random.Range(-halfZ, halfZ)) + planeCenter;
                break;
        }

        var go = Instantiate(prefab, pos, Quaternion.identity);

        var mover = go.GetComponent<OceanMover>();
        if (mover) mover.InitXZ(planeCenter, planeSize, spawnMargin);
        else Debug.LogWarning($"OceanSpawner: Spawned {prefab.name} has no OceanMover.");
    }

    void OnDrawGizmosSelected()
    {
        if (!planeRenderer) return;
        var b = planeRenderer.bounds;
        var size = new Vector2(b.size.x, b.size.z);
        var center = b.center;

        float halfX = Mathf.Max(0f, size.x * 0.5f - spawnMargin);
        float halfZ = Mathf.Max(0f, size.y * 0.5f - spawnMargin);

        Gizmos.color = Color.cyan;
 
        Vector3 a = center + new Vector3(-halfX, 0, -halfZ);
        Vector3 b1 = center + new Vector3(-halfX, 0, halfZ);
        Vector3 c = center + new Vector3(halfX, 0, halfZ);
        Vector3 d = center + new Vector3(halfX, 0, -halfZ);
        a.y = b.center.y; b1.y = a.y; c.y = a.y; d.y = a.y;

        Gizmos.DrawLine(a, b1); Gizmos.DrawLine(b1, c);
        Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
    }
}
