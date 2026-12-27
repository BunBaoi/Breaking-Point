using UnityEngine;

public class ItemCheckerForTips : MonoBehaviour
{
	[SerializeField]
	private InventoryManager inventoryManager;

	[SerializeField]
	private Item[] items;

	[SerializeField]
	private float[] tipIndexes;

	[SerializeField]
	private TipManager tipManager;

	[SerializeField]
	private string[] boolNames;

	private bool[] itemTipsShown;

	private void Start()
	{
		itemTipsShown = new bool[items.Length];
	}

	private void Update()
	{
		for (int i = 0; i < items.Length; i++)
		{
			if (inventoryManager.HasItem(items[i]) && !itemTipsShown[i])
			{
				int tipIndex = Mathf.FloorToInt(tipIndexes[i]);
				tipManager.ShowTip(tipIndex);
				BoolManager.Instance.SetBool(boolNames[i], value: true);
				itemTipsShown[i] = true;
			}
		}
	}

	private void SaveTipStatus()
	{
		for (int i = 0; i < itemTipsShown.Length; i++)
		{
			PlayerPrefs.SetInt($"TipShown_{i}", itemTipsShown[i] ? 1 : 0);
		}
		PlayerPrefs.Save();
	}

	private void LoadTipStatus()
	{
		for (int i = 0; i < itemTipsShown.Length; i++)
		{
			itemTipsShown[i] = PlayerPrefs.GetInt($"TipShown_{i}", 0) == 1;
		}
	}
}
