using UnityEngine;

public class ItemCheckManager : MonoBehaviour
{
	[SerializeField]
	private GameObject targetObject;

	[SerializeField]
	private string scriptToEnableOrDisableName;

	private MonoBehaviour scriptToEnableOrDisable;

	[SerializeField]
	private InventoryManager inventoryManager;

	[SerializeField]
	private Item itemToCheckFor;

	private void Start()
	{
		if (targetObject != null)
		{
			scriptToEnableOrDisable = targetObject.GetComponent(scriptToEnableOrDisableName) as MonoBehaviour;
			if (scriptToEnableOrDisable == null)
			{
				Debug.LogWarning("No script with name '" + scriptToEnableOrDisableName + "' found on " + targetObject.name + ".");
			}
		}
		else
		{
			Debug.LogWarning("Target object is not assigned.");
		}
	}

	private void Update()
	{
		Item equippedItem = inventoryManager.GetEquippedItem();
		if (equippedItem != null && equippedItem == itemToCheckFor)
		{
			EnableScript();
		}
		else
		{
			DisableScript();
		}
	}

	private void EnableScript()
	{
		if (scriptToEnableOrDisable != null && !scriptToEnableOrDisable.enabled)
		{
			scriptToEnableOrDisable.enabled = true;
			Debug.Log(scriptToEnableOrDisable.GetType().Name + " enabled.");
		}
	}

	private void DisableScript()
	{
		if (scriptToEnableOrDisable != null && scriptToEnableOrDisable.enabled)
		{
			scriptToEnableOrDisable.enabled = false;
			Debug.Log(scriptToEnableOrDisable.GetType().Name + " disabled.");
		}
	}
}
