using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

public class ActivateCutScene : MonoBehaviour
{
	[SerializeField]
	private PlayableDirector playableDirector;

	[SerializeField]
	private CinemachineVirtualCamera playerCamera;

	[SerializeField]
	private CinemachineVirtualCamera cutsceneCamera;

	[Header("Bool Conditions")]
	[SerializeField]
	private List<string> requiredBoolKeysTrue = new List<string>();

	[SerializeField]
	private List<string> requiredBoolKeysFalse = new List<string>();

	[Header("Cutscene Data")]
	[SerializeField]
	private CutsceneData cutsceneData;

	private int originalPlayerPriority;

	private void Start()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerVirtualCamera");
		if (gameObject != null)
		{
			playerCamera = gameObject.GetComponent<CinemachineVirtualCamera>();
		}
		originalPlayerPriority = playerCamera.Priority;
		cutsceneCamera.Priority = 0;
	}

	private bool CanStartCutscene()
	{
		if (CutsceneTracker.Instance.IsCutsceneCompleted(cutsceneData.cutsceneID))
		{
			return false;
		}
		if (!DialogueManager.Instance.canStartDialogue)
		{
			return false;
		}
		foreach (string item in requiredBoolKeysTrue)
		{
			if (!BoolManager.Instance.GetBool(item))
			{
				return false;
			}
		}
		foreach (string item2 in requiredBoolKeysFalse)
		{
			if (BoolManager.Instance.GetBool(item2))
			{
				return false;
			}
		}
		return true;
	}

	private void OnTriggerEnter(Collider collision)
	{
		if (collision.CompareTag("Player") && CanStartCutscene())
		{
			CutsceneTracker.Instance.MarkCutsceneAsCompleted(cutsceneData.cutsceneID);
			playerCamera.Priority = 0;
			cutsceneCamera.Priority = 20;
			playableDirector.Play();
			DialogueManager.Instance.SetInventoryActive(isActive: false);
			playableDirector.stopped += OnCutsceneFinished;
			GetComponent<BoxCollider>().enabled = false;
			// new Ray(Camera.main.transform.position, Camera.main.transform.forward);
		}
	}

	private void OnCutsceneFinished(PlayableDirector director)
	{
		playerCamera.Priority = originalPlayerPriority;
		cutsceneCamera.Priority = 0;
		playableDirector.stopped -= OnCutsceneFinished;
	}

	private void OnDestroy()
	{
		if (playableDirector != null)
		{
			playableDirector.stopped -= OnCutsceneFinished;
		}
	}
}
