using System;
using System.Collections.Generic;
using UnityEngine;

public class ObjectDeletionManager : MonoBehaviour
{
	[Serializable]
	public class ObjectDeletionRule
	{
		public GameObject targetObject;

		public List<string> requiredBools;
	}

	public List<ObjectDeletionRule> deletionRules = new List<ObjectDeletionRule>();

	private void Start()
	{
		LoadDeletedObjects();
		CheckAndDeleteObjects();
	}

	private void OnEnable()
	{
		BoolManager.Instance.OnBoolUpdated += CheckAndDeleteObjects;
	}

	private void OnDisable()
	{
		if (BoolManager.Instance != null)
		{
			BoolManager.Instance.OnBoolUpdated -= CheckAndDeleteObjects;
		}
	}

	private void CheckAndDeleteObjects()
	{
		foreach (ObjectDeletionRule deletionRule in deletionRules)
		{
			if (!(deletionRule.targetObject != null) || PlayerPrefs.HasKey(deletionRule.targetObject.name))
			{
				continue;
			}
			bool flag = true;
			foreach (string requiredBool in deletionRule.requiredBools)
			{
				if (!BoolManager.Instance.GetBool(requiredBool))
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				Debug.Log("Deleting object: " + deletionRule.targetObject.name);
				PlayerPrefs.SetInt(deletionRule.targetObject.name, 1);
				UnityEngine.Object.Destroy(deletionRule.targetObject);
			}
		}
	}

	private void LoadDeletedObjects()
	{
		foreach (ObjectDeletionRule deletionRule in deletionRules)
		{
			if (PlayerPrefs.GetInt(deletionRule.targetObject.name, 0) == 1)
			{
				Debug.Log("Object " + deletionRule.targetObject.name + " was previously deleted.");
				UnityEngine.Object.Destroy(deletionRule.targetObject);
			}
		}
	}
}
