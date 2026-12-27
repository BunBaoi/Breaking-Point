using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class CompanionScript : MonoBehaviour
{
	public enum CompanionState
	{
		Follow = 0,
		Idle = 1,
		Talking = 2,
		Teleporting = 3
	}

	[Header("AI Companion")]
	public NavMeshAgent AI;

	public Transform player;

	public float minDistanceToPlayer = 2f;

	public float maxDistanceToPlayer = 5f;

	public float companionSpeed = 3.5f;

	public CompanionState stateOfCompanion;

	private bool teleportLeft = true;

	private Animator animator;

	[Header("Companion Visuals")]
	public GameObject companionModel;

	private bool isVisible = true;

	[Header("Companion Audio")]
	public AudioSource audioSource;

	public AudioClip[] companionSounds;

	private Coroutine teleportRoutine;

	[Header("Keybindings")]
	private Vector3 lastPosition;

	private Vector3 destination;

	private void Start()
	{
		animator = GetComponentInChildren<Animator>();
		if (AI == null)
		{
			AI = GetComponent<NavMeshAgent>();
		}
		if (companionModel == null)
		{
			companionModel = base.gameObject;
		}
		AI.speed = companionSpeed;
		AI.stoppingDistance = minDistanceToPlayer;
		stateOfCompanion = CompanionState.Follow;
		lastPosition = base.transform.position;
		GameObject gameObject = GameObject.FindWithTag("Player");
		if (gameObject != null)
		{
			player = gameObject.transform;
		}
		isVisible = true;
	}

	private void Update()
	{
		switch (stateOfCompanion)
		{
		case CompanionState.Follow:
			FollowPlayer();
			break;
		case CompanionState.Talking:
			if (player != null)
			{
				Vector3 vector = player.position - base.transform.position;
				vector.y = 0f;
				if (vector != Vector3.zero)
				{
					base.transform.rotation = Quaternion.LookRotation(vector);
				}
			}
			break;
		}
		UpdateAnimation();
	}

	private void UpdateAnimation()
	{
		if (!(animator == null) && !(AI == null))
		{
			float magnitude = AI.velocity.magnitude;
			animator.SetFloat("speed", magnitude);
		}
	}

	public void FollowPlayer()
	{
		if (player == null)
		{
			return;
		}
		float num = Vector3.Distance(base.transform.position, player.position);
		Vector3 forward = player.forward;
		Vector3 vector = player.position - forward * minDistanceToPlayer;
		if (stateOfCompanion == CompanionState.Follow)
		{
			AI.isStopped = false;
			AI.SetDestination(vector);
			if (num <= minDistanceToPlayer)
			{
				AI.velocity = Vector3.zero;
			}
		}
		lastPosition = base.transform.position;
	}

	public void ToggleFollowing()
	{
		if (stateOfCompanion == CompanionState.Follow)
		{
			stateOfCompanion = CompanionState.Idle;
			AI.isStopped = true;
			Debug.Log("Companion stopped following");
		}
		else
		{
			stateOfCompanion = CompanionState.Follow;
			AI.isStopped = false;
			Debug.Log("Companion resumed following");
		}
	}

	public void ToggleTalking()
	{
		if (stateOfCompanion == CompanionState.Talking)
		{
			stateOfCompanion = CompanionState.Follow;
			if ((bool)audioSource && audioSource.isPlaying)
			{
				audioSource.Stop();
			}
			Debug.Log("Companion stopped talking");
			return;
		}
		stateOfCompanion = CompanionState.Talking;
		AI.isStopped = true;
		if (audioSource != null && companionSounds != null && companionSounds.Length != 0)
		{
			int num = Random.Range(0, companionSounds.Length);
			audioSource.clip = companionSounds[num];
			audioSource.Play();
		}
		Debug.Log("Companion talking");
	}

	public void TeleportToPosition(Vector3 position)
	{
		CompanionState companionState = stateOfCompanion;
		stateOfCompanion = CompanionState.Teleporting;
		Vector3 vector = position;
		Vector3 vector2;
		if (!NavMesh.SamplePosition(position, out var hit, 5f, -1))
		{
			Debug.LogWarning("Companion teleport position is not on NavMesh. Finding closest valid position.");
			Vector3[] array = new Vector3[5]
			{
				position + Vector3.up * 0.5f,
				player.position + player.right * 2f,
				player.position - player.right * 2f,
				player.position + player.forward * 2f,
				player.position - player.forward * 2f
			};
			for (int i = 0; i < array.Length; i++)
			{
				if (NavMesh.SamplePosition(array[i], out hit, 5f, -1))
				{
					vector = hit.position;
					vector2 = vector;
					Debug.Log("Found valid NavMesh position for companion: " + vector2.ToString());
					break;
				}
			}
			if (vector == position)
			{
				if (!NavMesh.SamplePosition(player.position, out hit, 10f, -1))
				{
					Debug.LogError("Cannot find any valid NavMesh position for companion teleport!");
					stateOfCompanion = companionState;
					return;
				}
				vector = hit.position;
				vector2 = vector;
				Debug.Log("Using fallback NavMesh position for companion: " + vector2.ToString());
			}
		}
		else
		{
			vector = hit.position;
		}
		AI.enabled = false;
		base.transform.position = vector;
		AI.enabled = true;
		stateOfCompanion = companionState;
		vector2 = vector;
		Debug.Log("Companion teleported to: " + vector2.ToString());
	}

	public void StartTeleportingToPlayer()
	{
		if (teleportRoutine == null)
		{
			teleportRoutine = StartCoroutine(TeleportWhenClearSight());
		}
	}

	private IEnumerator TeleportWhenClearSight()
	{
		while (!(player == null))
		{
			Vector3[] array = new Vector3[2]
			{
				-player.right,
				player.right
			};
			foreach (Vector3 vector in array)
			{
				Vector3 vector2 = player.position + vector * minDistanceToPlayer;
				vector2.y += 0.1f;
				if (!Physics.Linecast(vector2, player.position, out var _, LayerMask.GetMask("Default")))
				{
					TeleportToPosition(vector2);
					teleportRoutine = null;
					yield break;
				}
			}
			yield return new WaitForSeconds(0.25f);
		}
		teleportRoutine = null;
	}

	public void FacePlayer()
	{
		if (player != null)
		{
			Vector3 vector = player.position - base.transform.position;
			vector.y = 0f;
			if (vector != Vector3.zero)
			{
				Quaternion rotation = Quaternion.LookRotation(vector);
				base.transform.rotation = rotation;
			}
		}
	}

	public void ToggleVisibility()
	{
		isVisible = !isVisible;
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = isVisible;
		}
	}

	public void SetVisibility(bool visible)
	{
		if (visible != isVisible)
		{
			isVisible = visible;
			Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = visible;
			}
		}
	}

	public void DisappearFor(float duration)
	{
		StartCoroutine(DisappearAndReappear(duration));
	}

	private IEnumerator DisappearAndReappear(float duration)
	{
		SetVisibility(visible: false);
		yield return new WaitForSeconds(duration);
		SetVisibility(visible: true);
	}

	public void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Player") && Input.GetKeyUp(KeyCode.F))
		{
			ToggleTalking();
		}
	}
}
