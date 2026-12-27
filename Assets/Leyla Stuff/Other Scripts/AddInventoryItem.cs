using UnityEngine;

public class AddInventoryItem : MonoBehaviour
{
	[SerializeField]
	private InventoryManager inventoryManager;

	[SerializeField]
	private Item item;

	public void AddTheInventoryItem()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (inventoryManager == null)
		{
			inventoryManager = gameObject.GetComponent<InventoryManager>();
		}
		if (inventoryManager != null && item != null)
		{
			if (!inventoryManager.HasItem(item))
			{
				if (inventoryManager.AddItem(item))
				{
					Debug.Log("Starting item added: " + item.name);
				}
				else
				{
					Debug.LogWarning("Failed to add item. Inventory might be full.");
				}
			}
			else
			{
				Debug.Log("Player already has the item: " + item.name);
			}
		}
		else
		{
			Debug.LogError("InventoryManager or Item is not assigned!");
		}
	}
}
