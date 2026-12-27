using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemDatabase : MonoBehaviour
{
	public static ItemDatabase Instance;

	[Header("Items Database")]
	public List<Item> allItems = new List<Item>();

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
	}

	public Item GetItemByName(string itemName)
	{
		foreach (Item allItem in allItems)
		{
			if (allItem.itemName.Equals(itemName, StringComparison.OrdinalIgnoreCase))
			{
				return allItem;
			}
		}
		Debug.LogWarning("Item with name '" + itemName + "' not found!");
		return null;
	}
}
