using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CompassManager : MonoBehaviour
{
	public static CompassManager Instance;

	[SerializeField]
	private RectTransform compassRect;

	[SerializeField]
	private GameObject compassMarkerPrefab;

	[SerializeField]
	private float compassWidth = 2000f;

	[SerializeField]
	private Transform playerCamera;

	private Dictionary<Transform, RectTransform> objectiveMarkers = new Dictionary<Transform, RectTransform>();

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
	}

	private void Update()
	{
		if (playerCamera == null)
		{
			return;
		}
		float y = playerCamera.eulerAngles.y;
		foreach (KeyValuePair<Transform, RectTransform> objectiveMarker in objectiveMarkers)
		{
			Transform key = objectiveMarker.Key;
			RectTransform value = objectiveMarker.Value;
			float y2 = Quaternion.LookRotation(key.position - playerCamera.position).eulerAngles.y;
			float x = Mathf.DeltaAngle(y, y2) / 180f * (compassWidth / 2f);
			value.anchoredPosition = new Vector2(x, value.anchoredPosition.y);
		}
		float horizontalNormalizedPosition = y / 360f;
		ScrollRect componentInParent = compassRect.GetComponentInParent<ScrollRect>();
		if (componentInParent != null)
		{
			componentInParent.horizontalNormalizedPosition = horizontalNormalizedPosition;
		}
	}

	public void RegisterObjective(Transform objective)
	{
		if (!objectiveMarkers.ContainsKey(objective))
		{
			RectTransform component = Object.Instantiate(compassMarkerPrefab, compassRect).GetComponent<RectTransform>();
			objectiveMarkers.Add(objective, component);
		}
	}

	public void UnregisterObjective(Transform objective)
	{
		if (objectiveMarkers.TryGetValue(objective, out var value))
		{
			Object.Destroy(value.gameObject);
			objectiveMarkers.Remove(objective);
		}
	}
}
