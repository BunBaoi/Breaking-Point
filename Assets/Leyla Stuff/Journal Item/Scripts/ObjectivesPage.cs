using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Objectives Page", menuName = "Journal/Objectives Page")]
public class ObjectivesPage : JournalPage
{
	[Serializable]
	public class Objective
	{
		public string text;

		public List<string> boolKeys = new List<string>();
	}

	public List<Objective> objectives = new List<Objective>();

	public List<bool> GetChecklistStatus()
	{
		List<bool> list = new List<bool>();
		foreach (Objective objective in objectives)
		{
			bool item = true;
			foreach (string boolKey in objective.boolKeys)
			{
				if (!BoolManager.Instance.GetBool(boolKey))
				{
					item = false;
					break;
				}
			}
			list.Add(item);
		}
		return list;
	}
}
