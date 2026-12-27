using UnityEngine;

public class ItemDropZone : MonoBehaviour
{
	[SerializeField]
	private string boolName = "";

	[SerializeField]
	private LayerMask itemLayer;

	[SerializeField]
	private Item item;

	[SerializeField]
	private bool hasSetBool;

	private void OnTriggerStay(Collider other)
	{
		Debug.Log("OnTriggerStay called with: " + other.gameObject.name);
		if (((1 << other.gameObject.layer) & (int)itemLayer) != 0)
		{
			ItemPickUp component = other.GetComponent<ItemPickUp>();
			if (component != null)
			{
				Debug.Log("ItemPickUp found on: " + other.gameObject.name);
				if (component.item != null)
				{
					Debug.Log("ItemPickUp has an item: " + component.item.itemName);
				}
				if (component.item != null && component.item.itemPrefab == item.itemPrefab && !InventoryManager.Instance.HasItem(item))
				{
					Debug.Log("Item matches the prefab and is not in inventory.");
					if (!BoolManager.Instance.GetBool(boolName))
					{
						Debug.Log("Setting bool: " + boolName);
						BoolManager.Instance.SetBool(boolName, value: true);
						Debug.Log("Item dropped outside inventory: " + item.itemName);
						hasSetBool = true;
					}
					else
					{
						Debug.Log("Bool already set, not setting again.");
					}
				}
				else
				{
					Debug.Log("Item does not match prefab or is in inventory.");
				}
			}
			else
			{
				Debug.Log("ItemPickUp component not found on: " + other.gameObject.name);
			}
		}
		else
		{
			Debug.Log("Other object is not in the itemLayer: " + other.gameObject.name);
		}
	}
}
