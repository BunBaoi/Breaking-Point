using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BoolManager : MonoBehaviour
{
	public delegate void BoolUpdated();

	[SerializeField]
	private Dictionary<string, bool> boolDictionary = new Dictionary<string, bool>();

	[SerializeField]
	private List<string> boolKeys = new List<string>();

	public static BoolManager Instance { get; private set; }

	public event BoolUpdated OnBoolUpdated;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void OnApplicationQuit()
	{
		SaveBools();
	}

	private void OnApplicationPause(bool pause)
	{
		if (pause)
		{
			SaveBools();
		}
	}

	private void SaveBools()
	{
		PlayerPrefs.SetString("BoolKeys", string.Join(",", boolKeys.ToArray()));
		foreach (KeyValuePair<string, bool> item in boolDictionary)
		{
			PlayerPrefs.SetInt(item.Key, item.Value ? 1 : 0);
		}
		PlayerPrefs.Save();
	}

	private void LoadBools()
	{
		boolKeys.Clear();
		string[] array = PlayerPrefs.GetString("BoolKeys", "").Split(',');
		foreach (string text in array)
		{
			if (!string.IsNullOrEmpty(text))
			{
				boolKeys.Add(text);
				if (!boolDictionary.ContainsKey(text))
				{
					boolDictionary[text] = PlayerPrefs.GetInt(text, 0) == 1;
				}
			}
		}
	}

	public void SetBool(string boolName, bool value)
	{
		if (!boolDictionary.ContainsKey(boolName))
		{
			boolDictionary.Add(boolName, value);
			boolKeys.Add(boolName);
		}
		else
		{
			boolDictionary[boolName] = value;
		}
		SaveBools();
		OnBoolUpdated?.Invoke();
	}

	public void RemoveBool(string boolName)
	{
		if (boolDictionary.ContainsKey(boolName))
		{
			boolDictionary.Remove(boolName);
			boolKeys.Remove(boolName);
			SaveBools();
		}
	}

	public bool GetBool(string boolName)
	{
		if (boolDictionary.TryGetValue(boolName, out var value))
		{
			return value;
		}
		return false;
	}

	public List<string> GetBoolKeys()
	{
		return boolKeys;
	}

	public Dictionary<string, bool> GetBoolDictionary()
	{
		return boolDictionary;
	}

	public void ClearAllBools()
	{
		Debug.Log("clear all bools");
		boolDictionary.Clear();
		boolKeys.Clear();
		PlayerPrefs.DeleteKey("BoolKeys");
		PlayerPrefs.Save();
	}
}
