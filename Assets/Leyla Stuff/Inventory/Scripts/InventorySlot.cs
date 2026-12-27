using UnityEngine;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour
{
	public Image icon;

	public Image slotImage;

	public Image selectedSlotImage;

	public Sprite defaultImage;

	public Sprite equippedImage;

	private Item item;

	public void AddItem(Item newItem)
	{
		item = newItem;
		icon.sprite = item.itemIcon;
		icon.enabled = true;
		UpdateSelection(isSelected: false);
	}

	public void ClearSlot()
	{
		item = null;
		icon.enabled = false;
		UpdateSelection(isSelected: false);
	}

	public Item GetItem()
	{
		return item;
	}

	public void UpdateSlotImage(bool isEquipped)
	{
		if (isEquipped)
		{
			slotImage.sprite = equippedImage;
		}
		else
		{
			slotImage.sprite = defaultImage;
		}
	}

	public void UpdateSelection(bool isSelected)
	{
		if (selectedSlotImage != null)
		{
			selectedSlotImage.enabled = isSelected;
		}
	}
}
