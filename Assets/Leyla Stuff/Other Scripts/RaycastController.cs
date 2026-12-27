using System.Collections.Generic;
using Cinemachine;
using UnityEngine;

public class RaycastController : MonoBehaviour
{
	public string playerCameraTag = "PlayerCamera";

	public string gameplayCamTag = "PlayerVirtualCamera";

	public string[] raycastScriptNames;

	private CinemachineBrain brain;

	private MonoBehaviour[] raycastScripts;

	private void Start()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag(playerCameraTag);
		if (gameObject != null)
		{
			brain = gameObject.GetComponent<CinemachineBrain>();
		}
		if (brain == null)
		{
			Debug.LogWarning("CinemachineBrain not found on tagged PlayerCamera.");
		}
	}

	private void Update()
	{
		if (brain.ActiveVirtualCamera == null)
		{
			return;
		}
		bool flag = brain.ActiveVirtualCamera.VirtualCameraGameObject.CompareTag(gameplayCamTag);
		if (raycastScripts == null || raycastScripts.Length == 0)
		{
			raycastScripts = FindRaycastScriptsByNames();
		}
		MonoBehaviour[] array = raycastScripts;
		foreach (MonoBehaviour monoBehaviour in array)
		{
			if (monoBehaviour != null)
			{
				monoBehaviour.enabled = flag;
			}
		}
	}

	private MonoBehaviour[] FindRaycastScriptsByNames()
	{
		MonoBehaviour[] array = Object.FindObjectsOfType<MonoBehaviour>();
		List<MonoBehaviour> list = new List<MonoBehaviour>();
		MonoBehaviour[] array2 = array;
		foreach (MonoBehaviour monoBehaviour in array2)
		{
			string text = monoBehaviour.GetType().Name;
			string[] array3 = raycastScriptNames;
			foreach (string text2 in array3)
			{
				if (text == text2)
				{
					list.Add(monoBehaviour);
					break;
				}
			}
		}
		return list.ToArray();
	}
}
