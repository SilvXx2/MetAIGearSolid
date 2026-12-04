using UnityEngine;

public interface IAlertReceiver
{
    Vector3 AlertReceiverPosition { get; }
    void ReceiveTacticalAlert(Vector3 alertPosition);
}
