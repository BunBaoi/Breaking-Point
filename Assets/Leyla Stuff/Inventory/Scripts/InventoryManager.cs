using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryManager : MonoBehaviour
{
	public static InventoryManager Instance;

	private List<InventorySlot> slots = new List<InventorySlot>();

	private int selectedSlotIndex;

	private GameObject heldLeftHandItemInstance;

	private GameObject heldRightHandItemInstance;

	private Item currentItem;

	[Header("Setup Settings")]
	public int defaultSlotCount = 4;

	public GameObject inventorySlotPrefab;

	public Transform inventoryPanel;

	public Transform leftHandPosition;

	public Transform rightHandPosition;

	[SerializeField]
	private TMP_Text updateText;

	private Coroutine currentCoroutine;

	[Header("Layer Setup")]
	public LayerMask groundLayer;

	[SerializeField]
	private LayerMask itemLayer;

	[Header("Keybinds")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private TMP_Text equippedItemText;

	[SerializeField]
	private string scrollActionName = "Inventory Scroll";

	[SerializeField]
	private string dropActionName = "Drop";

	[SerializeField]
	private string slotActionsName = "Slot";

    [Header("Inventory Scroll Settings")]

    [SerializeField, Min(0f)]
    private float scrollCooldown = 0.1f;

    [SerializeField, Min(0f)]
    private float controllerScrollCooldown = 0.25f;

    private float lastScrollTime = float.NegativeInfinity;

	private InputAction scrollAction;

	private InputAction dropAction;

	private List<InputAction> slotActions = new List<InputAction>();

	private const float WeightThreshold1 = 10f;

	private const float WeightThreshold2 = 15f;

	private const float MaxSwitchableWeight = 10f;

	private bool isSwitchingDisabled;

	private ClimbingSystem climbingSystem;

	private void Awake()
	{
		DisableScriptsOnInventoryItems();
		if (inputActions == null)
		{
			inputActions = Resources.Load<InputActionAsset>("Keybinds/PlayerInputs");
			if (inputActions == null)
			{
				Debug.LogError("PlayerInputs asset not found in Resources/Keybinds folder!");
			}
		}
		DisableScriptsOnInventoryItems();
		CreateSlots(defaultSlotCount);
		scrollAction = inputActions.FindAction(scrollActionName);
		dropAction = inputActions.FindAction(dropActionName);
		if (scrollAction != null)
		{
			scrollAction.Enable();
		}
		if (dropAction != null)
		{
			dropAction.Enable();
		}
		for (int i = 0; i < defaultSlotCount; i++)
		{
			string actionNameOrId = slotActionsName + (i + 1);
			InputAction inputAction = inputActions.FindAction(actionNameOrId);
			if (inputAction != null)
			{
				slotActions.Add(inputAction);
				inputAction.Enable();
			}
		}
		if (Instance == null)
		{
			Instance = this;
		}
	}

	private void Start()
	{
		SelectSlot(0, -1);
		UpdateSlotImageForAllSlots(selectedSlotIndex);
	}

    public void SetInventoryActive(bool isActive)
    {
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.SetInventoryAndHandsActive(isActive);
        }
    }
    public void SaveInventory()
	{
		for (int i = 0; i < slots.Count; i++)
		{
			Item item = slots[i].GetItem();
			if (item != null)
			{
				PlayerPrefs.SetString("Inventory_Slot_" + i, item.name);
			}
			else
			{
				PlayerPrefs.SetString("Inventory_Slot_" + i, "");
			}
		}
		PlayerPrefs.SetInt("SelectedSlotIndex", selectedSlotIndex);
		PlayerPrefs.Save();
	}

	public void ClearInventory()
	{
		foreach (InventorySlot slot in slots)
		{
			slot.ClearSlot();
		}
		selectedSlotIndex = 0;
		UpdateSlotImageForAllSlots(selectedSlotIndex);
	}

	public void LoadInventory(List<string> inventoryItems)
	{
		for (int i = 0; i < inventoryItems.Count; i++)
		{
			string text = inventoryItems[i];
			Item item = FindItemByName(text);
			if (item != null && i < slots.Count)
			{
				slots[i].AddItem(item);
			}
			else
			{
				Debug.LogWarning("Item " + text + " not found or slot index out of range.");
			}
		}
		selectedSlotIndex = PlayerPrefs.GetInt("SelectedSlotIndex", 0);
		UpdateSlotImageForAllSlots(selectedSlotIndex);
	}

	public List<string> GetInventoryIDs()
	{
		List<string> list = new List<string>();
		foreach (InventorySlot slot in slots)
		{
			Item item = slot.GetItem();
			if (item != null)
			{
				list.Add(item.itemName);
			}
		}
		return list;
	}

	private Item FindItemByName(string itemName)
	{
		return ItemDatabase.Instance.GetItemByName(itemName);
	}

    private void Update()
    {
        if (dropAction != null && dropAction.triggered)
        {
            DropItem();
        }

        // Select the appropriate cooldown for the current device.
        bool isUsingController =
            KeyBindingManager.Instance != null &&
            KeyBindingManager.Instance.IsUsingController();

        float currentScrollCooldown = isUsingController
            ? controllerScrollCooldown
            : scrollCooldown;

        // Handle inventory scrolling.
        if (scrollAction != null)
        {
            float scrollValue = scrollAction.ReadValue<float>();

            if (scrollValue != 0f &&
                Time.time - lastScrollTime >= currentScrollCooldown)
            {
                if (scrollValue > 0f)
                {
                    ScrollInventory(-1);
                }
                else
                {
                    ScrollInventory(1);
                }

                lastScrollTime = Time.time;
            }
        }

        // Handle direct inventory slot selection.
        for (int i = 0; i < slotActions.Count; i++)
        {
            if (slotActions[i].triggered)
            {
                int previousIndex = selectedSlotIndex;

                SelectSlot(i, previousIndex);
                UpdateSlotImageForAllSlots(i);

                break;
            }
        }
    }

    private void UpdateSlotImageForAllSlots(int selectedSlotIndex)
	{
		for (int i = 0; i < slots.Count; i++)
		{
			if (i == selectedSlotIndex)
			{
				slots[i].UpdateSlotImage(isEquipped: true);
				slots[i].UpdateSelection(isSelected: true);
			}
			else
			{
				slots[i].UpdateSlotImage(isEquipped: false);
				slots[i].UpdateSelection(isSelected: false);
			}
		}
	}

	private void SelectSlot(int index, int previousIndex)
	{
		if (index >= 0 && index < slots.Count)
		{
			if (isSwitchingDisabled)
			{
				Debug.Log("Cannot switch items. The currently equipped item is too heavy!");
				return;
			}
			if (previousIndex >= 0 && previousIndex < slots.Count)
			{
				slots[previousIndex].UpdateSlotImage(isEquipped: false);
				slots[previousIndex].UpdateSelection(isSelected: false);
				RectTransform component = slots[previousIndex].GetComponent<RectTransform>();
				if (component != null)
				{
					StartCoroutine(ScaleSlotOverTime(component, component.localScale, Vector3.one, 0.3f));
				}
			}
			selectedSlotIndex = index;
			slots[selectedSlotIndex].UpdateSlotImage(isEquipped: true);
			slots[selectedSlotIndex].UpdateSelection(isSelected: true);
			RectTransform component2 = slots[selectedSlotIndex].GetComponent<RectTransform>();
			if (component2 != null)
			{
				StartCoroutine(ScaleSlotOverTime(component2, component2.localScale, new Vector3(1.5f, 1.5f, 1f), 0.3f));
			}
			UpdateEquippedItem();
		}
		else
		{
			Debug.LogWarning("Invalid slot index: " + index + ". Available slots: " + slots.Count);
		}
	}

	private IEnumerator ScaleSlotOverTime(RectTransform rectTransform, Vector3 fromScale, Vector3 toScale, float duration)
	{
		float elapsedTime = 0f;
		while (elapsedTime < duration)
		{
			rectTransform.localScale = Vector3.Lerp(fromScale, toScale, elapsedTime / duration);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		rectTransform.localScale = toScale;
	}

	public void CreateSlots(int slotCount)
	{
		for (int i = 0; i < slotCount; i++)
		{
			GameObject obj = Object.Instantiate(inventorySlotPrefab, inventoryPanel);
			InventorySlot component = obj.GetComponent<InventorySlot>();
			slots.Add(component);
			obj.name = "Slot_" + i;
		}
	}

	public bool HasItem(Item item)
	{
		foreach (InventorySlot slot in slots)
		{
			if (slot.GetItem() == item)
			{
				return true;
			}
		}
		return false;
	}

	public void RemoveItem(Item item)
	{
		foreach (InventorySlot slot in slots)
		{
			if (slot.GetItem() == item)
			{
				slot.ClearSlot();
				break;
			}
		}
	}

	public bool AddItem(Item item)
	{
		Debug.Log("Attempting to add item: " + item.name);
		if (isSwitchingDisabled)
		{
			Debug.Log("Cannot pick up new items while a heavy item is equipped!");
			return false;
		}
		if (slots[selectedSlotIndex].GetItem() != null)
		{
			Debug.Log($"Slot {selectedSlotIndex} is occupied. Finding next available slot.");
		}
		if (selectedSlotIndex >= 0 && selectedSlotIndex < slots.Count)
		{
			RectTransform component = slots[selectedSlotIndex].GetComponent<RectTransform>();
			if (component != null)
			{
				StartCoroutine(ScaleSlotOverTime(component, component.localScale, Vector3.one, 0.3f));
			}
		}
		if (slots[selectedSlotIndex].GetItem() == null)
		{
			slots[selectedSlotIndex].AddItem(item);
			EquipItem(item);
			DisableItemPickup(item);
			RectTransform component2 = slots[selectedSlotIndex].GetComponent<RectTransform>();
			if (component2 != null)
			{
				StartCoroutine(ScaleSlotOverTime(component2, component2.localScale, new Vector3(1.5f, 1.5f, 1f), 0.3f));
			}
			return true;
		}
		for (int i = 0; i < slots.Count; i++)
		{
			int index = (selectedSlotIndex + i) % slots.Count;
			if (slots[index].GetItem() == null)
			{
				slots[index].AddItem(item);
				selectedSlotIndex = index;
				EquipItem(item);
				DisableItemPickup(item);
				RectTransform component3 = slots[selectedSlotIndex].GetComponent<RectTransform>();
				if (component3 != null)
				{
					StartCoroutine(ScaleSlotOverTime(component3, component3.localScale, new Vector3(1.5f, 1.5f, 1f), 0.3f));
				}
				return true;
			}
		}
		Debug.Log("Inventory is full!");
		return false;
	}

	public void DisableItemPickup(Item item)
	{
		GameObject gameObject = FindItemInScene(item);
		if (gameObject == null)
		{
			Debug.LogWarning("Item instance not found in the scene: " + item.itemPrefab.name);
			return;
		}
		Debug.Log("Disabling ItemPickUp on item: " + gameObject.name);
		ItemPickUp component = gameObject.GetComponent<ItemPickUp>();
		if (component != null)
		{
			Debug.Log("ItemPickUp script found. Disabling it.");
			component.enabled = false;
		}
		else
		{
			Debug.Log("No ItemPickUp script attached to item.");
		}
		MonoBehaviour[] components = gameObject.GetComponents<MonoBehaviour>();
		foreach (MonoBehaviour monoBehaviour in components)
		{
			if (!(monoBehaviour is ItemPickUp))
			{
				Debug.Log("Enabling script: " + monoBehaviour.GetType().Name);
				monoBehaviour.enabled = true;
			}
		}
	}

	public void EnableItemPickup(Item item)
	{
		GameObject gameObject = FindItemInScene(item);
		if (gameObject == null)
		{
			Debug.LogWarning("Item instance not found in the scene: " + item.itemPrefab.name);
			return;
		}
		Debug.Log("Enabling ItemPickUp on item: " + gameObject.name);
		Component[] components = gameObject.GetComponents<Component>();
		foreach (Component component in components)
		{
			if (!(component is ItemPickUp))
			{
				Debug.Log("Disabling component: " + component.GetType().Name);
				Behaviour behaviour = component as Behaviour;
				if (behaviour != null)
				{
					behaviour.enabled = false;
				}
			}
			else
			{
				Debug.Log("Enabling ItemPickUp component.");
				ItemPickUp itemPickUp = component as ItemPickUp;
				if (itemPickUp != null)
				{
					itemPickUp.enabled = true;
				}
			}
		}
	}

	private GameObject FindItemInScene(Item item)
	{
		GameObject[] array = Object.FindObjectsOfType<GameObject>();
		foreach (GameObject gameObject in array)
		{
			if (gameObject.name == item.itemPrefab.name || gameObject.name == item.itemPrefab.name + "(Clone)")
			{
				return gameObject;
			}
		}
		return null;
	}

	public void DropItem()
	{
		InventorySlot inventorySlot = slots[selectedSlotIndex];
		Item item = inventorySlot.GetItem();
		if (!(item != null))
		{
			return;
		}
		if (item.isBound)
		{
			if (currentCoroutine != null)
			{
				StopCoroutine(currentCoroutine);
			}
			updateText.text = "";
			currentCoroutine = StartCoroutine(DisplayUpdateMessage("Item cannot be dropped, it's bound!"));
			Debug.Log("This item is bound and cannot be dropped.");
			return;
		}
		inventorySlot.ClearSlot();
		if (heldLeftHandItemInstance != null)
		{
			Object.Destroy(heldLeftHandItemInstance);
			heldLeftHandItemInstance = null;
		}
		if (heldRightHandItemInstance != null)
		{
			Object.Destroy(heldRightHandItemInstance);
			heldRightHandItemInstance = null;
		}
		SpawnDroppedItem(item);
		currentItem = null;
		isSwitchingDisabled = false;
	}

	private IEnumerator DisplayUpdateMessage(string message)
	{
		updateText.text = message;
		updateText.gameObject.SetActive(value: true);
		yield return new WaitForSeconds(1.5f);
		updateText.text = "";
		updateText.gameObject.SetActive(value: false);
	}

	private void SpawnDroppedItem(Item item)
	{
		if (item.itemPrefab != null)
		{
			if (Physics.Raycast(leftHandPosition.position + Vector3.up * 10f, Vector3.down, out var hitInfo, float.PositiveInfinity, groundLayer))
			{
				Vector3 point = hitInfo.point;
				GameObject gameObject = Object.Instantiate(item.itemPrefab, point, Quaternion.identity);
				ObjectTracker.Instance.TrackDroppedItem(item.itemPrefab.name, gameObject.transform.position);
				MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
				if (component != null)
				{
					float y = component.bounds.size.y;
					Vector3 position = point + Vector3.up * (y / 2f);
					gameObject.transform.position = position;
					gameObject.transform.rotation = Quaternion.Euler(0f, leftHandPosition.eulerAngles.y, 0f);
				}
				else
				{
					Debug.LogWarning("No MeshRenderer found on item prefab.");
				}
				gameObject.GetComponent<ItemPickUp>().item = item;
			}
			else
			{
				Debug.LogWarning("No ground detected. Item may drop in mid-air.");
				Vector3 position2 = leftHandPosition.position - Vector3.up * 1f;
				GameObject gameObject2 = Object.Instantiate(item.itemPrefab, position2, Quaternion.identity);
				gameObject2.GetComponent<ItemPickUp>().item = item;
				ObjectTracker.Instance.TrackDroppedItem(item.itemPrefab.name, gameObject2.transform.position);
			}
			EnableItemPickup(item);
		}
		else
		{
			Debug.LogWarning("Item prefab not assigned!");
		}
	}

	public void ScrollInventory(int direction)
	{
		if (isSwitchingDisabled)
		{
			Debug.Log("Cannot switch items. The currently equipped item is too heavy!");
			return;
		}
		int previousIndex = selectedSlotIndex;
		selectedSlotIndex += direction;
		if (selectedSlotIndex >= slots.Count)
		{
			selectedSlotIndex = 0;
		}
		if (selectedSlotIndex < 0)
		{
			selectedSlotIndex = slots.Count - 1;
		}
		SelectSlot(selectedSlotIndex, previousIndex);
		UpdateEquippedItem();
	}

	private void UpdateEquippedItem()
	{
		Item item = slots[selectedSlotIndex].GetItem();
		_ = item != null;
		EquipItem(item);
	}

	public Item GetEquippedItem()
	{
		if (selectedSlotIndex >= 0 && selectedSlotIndex < slots.Count)
		{
			InventorySlot inventorySlot = slots[selectedSlotIndex];
			if (inventorySlot != null && inventorySlot.GetItem() != null)
			{
				return inventorySlot.GetItem();
			}
		}
		else
		{
			Debug.LogWarning("Selected slot index is out of range.");
		}
		return null;
	}

	public void EquipItem(Item item)
	{
		if (heldLeftHandItemInstance != null)
		{
			Object.Destroy(heldLeftHandItemInstance);
			heldLeftHandItemInstance = null;
		}
		if (heldRightHandItemInstance != null)
		{
			Object.Destroy(heldRightHandItemInstance);
			heldRightHandItemInstance = null;
		}
		if (item != null)
		{
			if (item.weight > 10f)
			{
				slots[selectedSlotIndex].UpdateSlotImage(isEquipped: true);
				slots[selectedSlotIndex].UpdateSelection(isSelected: true);
				EquipItemWithWeightRestrictions(item);
			}
			else
			{
				slots[selectedSlotIndex].UpdateSlotImage(isEquipped: true);
				slots[selectedSlotIndex].UpdateSelection(isSelected: true);
				EquipNormalItem(item);
			}
			if (item.playerInputs != null && item.playerInputs.Length != 0)
			{
				equippedItemText.text = "Item Keybind: " + GetReboundKeyNames(item);
			}
			else
			{
				equippedItemText.text = "";
			}
		}
		else
		{
			equippedItemText.text = "";
		}
	}

	private string GetReboundKeyNames(Item item)
	{
		if (item.playerInputs == null || item.playerInputs.Length == 0)
		{
			return "Unknown Input";
		}
		string[] array = item.playerInputs.Select((string inputName) =>
		{
			InputAction inputAction = inputActions.FindAction(inputName);
			if (inputAction != null && inputAction.controls.Count > 0)
			{
				int num = (KeyBindingManager.Instance.IsUsingController() ? 1 : 0);
				if (inputAction.bindings.Count > num)
				{
					InputBinding inputBinding = inputAction.bindings[num];
					return KeyBindingManager.Instance.GetSanitisedKeyName(inputBinding.effectivePath);
				}
			}
			return inputName;
		}).ToArray();
		if (array.Length == 1)
		{
			return array[0];
		}
		if (array.Length == 2)
		{
			return array[0] + " & " + array[1];
		}
		string text = array[^1];
		return string.Join(", ", array.Take(array.Length - 1)) + " & " + text;
	}

	private void PositionIcepickByHinge(GameObject icepickInstance, Transform handPosition)
	{
		if (!(icepickInstance == null) && !(handPosition == null))
		{
			Transform transform = icepickInstance.transform.Find("IcepickHinge");
			if (transform != null)
			{
				Vector3 vector = handPosition.position - transform.position;
				icepickInstance.transform.position += vector;
				Debug.Log("Positioned icepick by the hinge point for " + handPosition.name);
			}
			else
			{
				Debug.LogWarning("IcepickHinge not found on the instantiated icepick");
			}
		}
	}

	private void EquipNormalItem(Item item)
	{
		if (item.handType == Item.HandType.SingleHand)
		{
			heldLeftHandItemInstance = Object.Instantiate(item.itemPrefab, leftHandPosition.position, leftHandPosition.rotation);
			heldLeftHandItemInstance.transform.SetParent(leftHandPosition);
			heldLeftHandItemInstance.transform.localScale = new Vector3(1f, 1f, 1f);
			if (item.name.ToLower().Contains("icepick") || item.itemPrefab.CompareTag("Icepick"))
			{
				PositionIcepickByHinge(heldLeftHandItemInstance, leftHandPosition);
			}
			DisablePickUpCollider(heldLeftHandItemInstance);
		}
		else if (item.handType == Item.HandType.DoubleHand)
		{
			heldLeftHandItemInstance = Object.Instantiate(item.itemPrefab, leftHandPosition.position, leftHandPosition.rotation);
			heldLeftHandItemInstance.transform.SetParent(leftHandPosition);
			heldLeftHandItemInstance.transform.localScale = new Vector3(-1f, 1f, 1f);
			if (item.name.ToLower().Contains("icepick") || item.itemPrefab.CompareTag("Icepick"))
			{
				PositionIcepickByHinge(heldLeftHandItemInstance, leftHandPosition);
			}
			heldRightHandItemInstance = Object.Instantiate(item.itemPrefab, rightHandPosition.position, rightHandPosition.rotation);
			heldRightHandItemInstance.transform.SetParent(rightHandPosition);
			heldRightHandItemInstance.transform.localScale = new Vector3(1f, 1f, 1f);
			if (item.name.ToLower().Contains("icepick") || item.itemPrefab.CompareTag("Icepick"))
			{
				PositionIcepickByHinge(heldRightHandItemInstance, rightHandPosition);
			}
			DisablePickUpCollider(heldLeftHandItemInstance);
			DisablePickUpCollider(heldRightHandItemInstance);
		}
		currentItem = item;
		isSwitchingDisabled = false;
	}

	private void DisablePickUpCollider(GameObject itemInstance)
	{
		if (itemInstance != null)
		{
			Collider component = itemInstance.GetComponent<Collider>();
			if (component != null)
			{
				component.enabled = false;
				Debug.Log("Disabled collider on parent: " + itemInstance.name);
			}
			else
			{
				Debug.LogWarning("No collider found on parent " + itemInstance.name);
			}
			Transform transform = itemInstance.transform.Find("Pick Up Collider");
			if (transform != null)
			{
				Collider component2 = transform.GetComponent<Collider>();
				if (component2 != null)
				{
					component2.enabled = false;
					Debug.Log("Disabled 'Pick Up Collider' on child: " + transform.name);
				}
			}
			else
			{
				Debug.LogWarning("No 'Pick Up Collider' found on " + itemInstance.name);
			}
		}
		else
		{
			Debug.LogWarning("itemInstance is null");
		}
	}

	private void EquipItemWithWeightRestrictions(Item item)
	{
		if (item.handType == Item.HandType.SingleHand)
		{
			heldLeftHandItemInstance = Object.Instantiate(item.itemPrefab, leftHandPosition.position, leftHandPosition.rotation);
			heldLeftHandItemInstance.transform.SetParent(leftHandPosition);
			heldLeftHandItemInstance.transform.localScale = new Vector3(1f, 1f, 1f);
			if (item.name.ToLower().Contains("icepick") || item.itemPrefab.CompareTag("Icepick"))
			{
				PositionIcepickByHinge(heldLeftHandItemInstance, leftHandPosition);
			}
			DisablePickUpCollider(heldLeftHandItemInstance);
		}
		else if (item.handType == Item.HandType.DoubleHand)
		{
			heldLeftHandItemInstance = Object.Instantiate(item.itemPrefab, leftHandPosition.position, leftHandPosition.rotation);
			heldLeftHandItemInstance.transform.SetParent(leftHandPosition);
			heldLeftHandItemInstance.transform.localScale = new Vector3(-1f, 1f, 1f);
			if (item.name.ToLower().Contains("icepick") || item.itemPrefab.CompareTag("Icepick"))
			{
				PositionIcepickByHinge(heldLeftHandItemInstance, leftHandPosition);
			}
			DisablePickUpCollider(heldLeftHandItemInstance);
			heldRightHandItemInstance = Object.Instantiate(item.itemPrefab, rightHandPosition.position, rightHandPosition.rotation);
			heldRightHandItemInstance.transform.SetParent(rightHandPosition);
			heldRightHandItemInstance.transform.localScale = new Vector3(1f, 1f, 1f);
			if (item.name.ToLower().Contains("icepick") || item.itemPrefab.CompareTag("Icepick"))
			{
				PositionIcepickByHinge(heldRightHandItemInstance, rightHandPosition);
			}
			DisablePickUpCollider(heldRightHandItemInstance);
		}
		currentItem = item;
		isSwitchingDisabled = true;
	}

	public float GetTotalWeight()
	{
		float num = 0f;
		foreach (InventorySlot slot in slots)
		{
			Item item = slot.GetItem();
			if (item != null)
			{
				num += item.weight;
			}
		}
		return num;
	}

	private void DisableScriptsOnInventoryItems()
	{
		GameObject[] array = FindObjectsInLayer(itemLayer);
		for (int i = 0; i < array.Length; i++)
		{
			MonoBehaviour[] components = array[i].GetComponents<MonoBehaviour>();
			foreach (MonoBehaviour monoBehaviour in components)
			{
				if (monoBehaviour.GetType() != typeof(ItemPickUp))
				{
					monoBehaviour.enabled = false;
				}
			}
		}
	}

	private GameObject[] FindObjectsInLayer(LayerMask layerMask)
	{
		GameObject[] array = Object.FindObjectsOfType<GameObject>();
		List<GameObject> list = new List<GameObject>();
		GameObject[] array2 = array;
		foreach (GameObject gameObject in array2)
		{
			if (((1 << gameObject.layer) & (int)layerMask) != 0)
			{
				list.Add(gameObject);
			}
		}
		return list.ToArray();
	}
}
