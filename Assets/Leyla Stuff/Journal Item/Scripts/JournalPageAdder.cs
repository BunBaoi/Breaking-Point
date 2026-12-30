using UnityEngine;

public class JournalPageAdder : MonoBehaviour
{
	[SerializeField]
	private PageTracker pageTracker;

	public void AddTextPage(TextPage textPage)
	{
		if (PageTracker.Instance != null && textPage != null)
		{
			PageTracker.Instance.AddPage(textPage);
		}
	}

	public void AddObjectivesPage(ObjectivesPage objectivesPage)
	{
		if (PageTracker.Instance != null && objectivesPage != null)
		{
			PageTracker.Instance.AddPage(objectivesPage);
		}
	}
}
