using UnityEngine;

public class QTETrigger : MonoBehaviour
{
    [SerializeField] private bool triggered;

    public Transform theTargetPlace;

    [SerializeField] private QTETrigger nextTrigger;

    private bool allowAutoTrigger = true;

    public void TriggerManually()
    {
        TryTriggerManually();
    }

    public bool TryTriggerManually()
    {
        QTEManager manager = QTEManager.Instance;

        if (triggered ||
            manager == null ||
            !manager.CanStartQTE ||
            manager.IsQTEActive)
        {
            return false;
        }

        triggered = true;
        manager.StartQTE(theTargetPlace, nextTrigger, this);
        return true;
    }

    private void OnTriggerEnter(Collider other)
    {
        QTEManager manager = QTEManager.Instance;

        if (!other.CompareTag("Player") ||
            !allowAutoTrigger ||
            triggered ||
            manager == null ||
            !manager.CanStartQTE ||
            manager.IsQTESequenceActive)
        {
            return;
        }

        triggered = true;
        manager.StartQTE(theTargetPlace, nextTrigger, this);
    }

    public void DisableAutoTrigger()
    {
        allowAutoTrigger = false;
    }

    public void ResetTrigger()
    {
        // Called only for a trigger in the interrupted QTE chain.
        triggered = false;
        allowAutoTrigger = true;
    }
}
