using System.Collections.Generic;
using UnityEngine;

public static class TacticalAlertBus
{
    private static readonly List<IAlertReceiver> receivers = new List<IAlertReceiver>();
    private static Vector3 lastAlertPosition;
    private static float lastAlertTime = -999f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        receivers.Clear();
        lastAlertPosition = Vector3.zero;
        lastAlertTime = -999f;
    }

    public static void Register(IAlertReceiver receiver)
    {
        if (receiver == null || receivers.Contains(receiver)) return;
        receivers.Add(receiver);
    }

    public static void Unregister(IAlertReceiver receiver)
    {
        if (receiver == null) return;
        receivers.Remove(receiver);
    }

    public static int Broadcast(Vector3 alertPosition, float radius)
    {
        lastAlertPosition = alertPosition;
        lastAlertTime = Time.time;

        float sqrRadius = radius * radius;
        int notified = 0;

        for (int i = receivers.Count - 1; i >= 0; i--)
        {
            IAlertReceiver receiver = receivers[i];
            if (receiver == null || (receiver is Object unityObj && unityObj == null))
            {
                receivers.RemoveAt(i);
                continue;
            }

            Vector3 diff = receiver.AlertReceiverPosition - alertPosition;
            diff.y = 0f;
            if (diff.sqrMagnitude <= sqrRadius)
            {
                receiver.ReceiveTacticalAlert(alertPosition);
                notified++;
            }
        }

        return notified;
    }

    public static bool HasRecentAlert(Vector3 observerPosition, float radius, float windowSeconds)
    {
        if (lastAlertTime < 0f || Time.time - lastAlertTime > windowSeconds)
        {
            return false;
        }

        Vector3 diff = observerPosition - lastAlertPosition;
        diff.y = 0f;
        return diff.sqrMagnitude <= radius * radius;
    }
}
