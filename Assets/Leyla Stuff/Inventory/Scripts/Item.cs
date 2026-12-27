using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class Item : ScriptableObject
{
	public enum ItemType
	{
		Tool = 0,
		Consumable = 1
	}

	public enum HandType
	{
		SingleHand = 0,
		DoubleHand = 1
	}

	public string itemName;

	public Sprite itemIcon;

	public ItemType itemType;

	public string description;

	public string[] playerInputs;

	public GameObject itemPrefab;

	public float weight;

	public HandType handType;

	public bool isBound;
}
