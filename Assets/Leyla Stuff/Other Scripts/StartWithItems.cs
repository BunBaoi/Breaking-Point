using UnityEngine;

public class StartWithItems : MonoBehaviour
{
	[SerializeField]
	private InventoryManager inventoryManager;

	[SerializeField]
	private Item journalItem;

	private void Start()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (inventoryManager == null)
		{
			inventoryManager = gameObject.GetComponent<InventoryManager>();
		}
		if (inventoryManager != null && journalItem != null)
		{
			if (!inventoryManager.HasItem(journalItem))
			{
				if (inventoryManager.AddItem(journalItem))
				{
					Debug.Log("Starting item added: " + journalItem.name);
				}
				else
				{
					Debug.LogWarning("Failed to add item. Inventory might be full.");
				}
			}
			else
			{
				Debug.Log("Player already has the item: " + journalItem.name);
			}
		}
		else
		{
			Debug.LogError("InventoryManager or Item is not assigned!");
		}
	}

	private void Update()
	{
	}
}
