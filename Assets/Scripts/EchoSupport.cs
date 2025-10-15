using System;
using System.Collections.Generic;

public struct EchoEvent
{
    public float range;
    public float bearingDeg;   
    public float intensity;
    public float createdAt;

    public EchoEvent(float r, float b, float i, float t)
    {
        range = r;
        bearingDeg = b;
        intensity = i;
        createdAt = t;
    }
}

public static class EchoBus
{
    static readonly Queue<EchoEvent> q = new();

    public static event Action<EchoEvent> EchoAdded;

    public static void Enqueue(EchoEvent e)
    {
        q.Enqueue(e);
        EchoAdded?.Invoke(e); 
    }

    public static bool TryPeek(out EchoEvent e)
    {
        if (q.Count > 0) { e = q.Peek(); return true; }
        e = default;
        return false;
    }

    public static bool TryDequeue(out EchoEvent e)
    {
        if (q.Count > 0) { e = q.Dequeue(); return true; }
        e = default;
        return false;
    }

    public static int Count => q.Count;
}
