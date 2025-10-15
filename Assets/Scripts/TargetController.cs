using UnityEngine;

public class TargetController : MonoBehaviour
{
    [Range(0f, 1f)] public float sensorReflectivity = 0.6f;

    public enum TargetKind { FishSmall, FishLarge, Sub }
    public TargetKind kind = TargetKind.FishSmall;
}
