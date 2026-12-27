using UnityEngine;

public class QTETrigger : MonoBehaviour
{
	[SerializeField]
	private bool triggered;

	public Transform theTargetPlace;

	[SerializeField]
	private QTETrigger nextTrigger;

	private bool allowAutoTrigger = true;

	public void TriggerManually()
	{
		if (!triggered)
		{
			triggered = true;
			QTEManager.Instance.StartQTE(theTargetPlace, nextTrigger);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (allowAutoTrigger && !triggered && other.CompareTag("Player"))
		{
			triggered = true;
			QTEManager.Instance.StartQTE(theTargetPlace, nextTrigger);
		}
	}

	public void DisableAutoTrigger()
	{
		allowAutoTrigger = false;
	}
}
