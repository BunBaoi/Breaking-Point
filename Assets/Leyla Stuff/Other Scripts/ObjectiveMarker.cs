using System.Collections.Generic;
using UnityEngine;

public class ObjectiveMarker : MonoBehaviour
{
	[Tooltip("The prefab to use as a marker (e.g. exclamation point, icon, etc.)")]
	[SerializeField]
	private GameObject markerPrefab;

	[Tooltip("Offset above the object’s head")]
	[SerializeField]
	private Vector3 offset = new Vector3(0f, 2f, 0f);

	[Header("Marker Shows When ALL These Bools Are True")]
	[SerializeField]
	private List<string> showIfBoolsTrue = new List<string>();

	[Header("Marker Hides When ANY of These Bools Are True")]
	[SerializeField]
	private List<string> hideIfBoolsTrue = new List<string>();

	private GameObject instantiatedMarker;

	private bool isRegisteredWithCompass;

	private void Start()
	{
		if (markerPrefab != null)
		{
			instantiatedMarker = Object.Instantiate(markerPrefab, base.transform);
			instantiatedMarker.transform.localPosition = offset;
		}
		if (BoolManager.Instance != null)
		{
			UpdateMarkerVisibility();
			BoolManager.Instance.OnBoolUpdated += UpdateMarkerVisibility;
		}
	}

	private void LateUpdate()
	{
		if (instantiatedMarker != null)
		{
			GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
			if (gameObject != null)
			{
				Transform target = gameObject.transform;
				instantiatedMarker.transform.LookAt(target);
			}
		}
	}

	private void OnDestroy()
	{
		if (BoolManager.Instance != null)
		{
			BoolManager.Instance.OnBoolUpdated -= UpdateMarkerVisibility;
		}
		if (isRegisteredWithCompass)
		{
			CompassManager.Instance?.UnregisterObjective(base.transform);
		}
	}

	private void UpdateMarkerVisibility()
	{
		if (BoolManager.Instance == null)
		{
			return;
		}
		bool flag = true;
		foreach (string item in showIfBoolsTrue)
		{
			if (!BoolManager.Instance.GetBool(item))
			{
				flag = false;
				break;
			}
		}
		bool flag2 = false;
		foreach (string item2 in hideIfBoolsTrue)
		{
			if (BoolManager.Instance.GetBool(item2))
			{
				flag2 = true;
				break;
			}
		}
		bool flag3 = flag && !flag2;
		if (instantiatedMarker != null)
		{
			instantiatedMarker.SetActive(flag3);
		}
		if (flag3 && !isRegisteredWithCompass)
		{
			CompassManager.Instance?.RegisterObjective(base.transform);
			isRegisteredWithCompass = true;
		}
		else if (!flag3 && isRegisteredWithCompass)
		{
			CompassManager.Instance?.UnregisterObjective(base.transform);
			isRegisteredWithCompass = false;
		}
	}
}
