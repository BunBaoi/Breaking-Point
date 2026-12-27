using System.Collections.Generic;
using UnityEngine;

public class PageTracker : MonoBehaviour
{
	[SerializeField]
	private List<JournalPage> pages = new List<JournalPage>();

	[SerializeField]
	private List<JournalPage> allAvailablePages;

	private int currentPageIndex;

	public int CurrentPageIndex => currentPageIndex;

	public List<JournalPage> Pages => pages;

	public static PageTracker Instance { get; private set; }

	private void Awake()
	{
		if (Instance != null)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			Instance = this;
		}
	}

	public JournalPage FindJournalPageByID(string pageID)
	{
		foreach (JournalPage allAvailablePage in allAvailablePages)
		{
			if (allAvailablePage.pageID == pageID)
			{
				return allAvailablePage;
			}
		}
		return null;
	}

	public void AddPage(JournalPage newPage)
	{
		if (newPage != null)
		{
			pages.Add(newPage);
		}
	}

	public void NextPage()
	{
		if (currentPageIndex + 2 < pages.Count)
		{
			currentPageIndex += 2;
		}
	}

	public void PreviousPage()
	{
		if (currentPageIndex > 0)
		{
			currentPageIndex -= 2;
		}
	}

	public void ClearPages()
	{
		pages.Clear();
		currentPageIndex = 0;
	}

	public void SetCurrentPageIndex(int newIndex)
	{
		if (newIndex >= 0 && newIndex < pages.Count)
		{
			currentPageIndex = newIndex;
		}
	}
}
