using System.Collections.Generic;
using UnityEngine;

public class SnowSystem : MonoBehaviour
{
	private class SnowCellInfo
	{
		public GameObject snowObject;

		public float visibilityLevel = 1f;

		public bool markedForRemoval;

		public SnowCellInfo(GameObject obj)
		{
			snowObject = obj;
			visibilityLevel = 0f;
		}
	}

	public Transform player;

	public GameObject snowParticlePrefab;

	public float gridSize = 20f;

	public float activationDistance = 40f;

	public float deactivationDistance = 60f;

	[Header("Height Settings")]
	public float heightAbovePlayer = 15f;

	public float maxSnowHeight = 5000f;

	public float minSnowHeight = -100f;

	public LayerMask terrainLayer;

	public float raycastDistance = 100f;

	[Header("Pooling Settings")]
	public int initialPoolSize = 30;

	public int maxPoolSize = 60;

	[Header("Snow Prewarm Settings")]
	public float prewarmTime = 5f;

	[Header("Predictive Spawning")]
	public float predictionMultiplier = 1.5f;

	public float playerVelocityInfluence = 20f;

	[Header("Visual Transition")]
	public float fadeInTime = 0.5f;

	public float fadeOutTime = 1f;

	private Dictionary<Vector2Int, SnowCellInfo> activeSnowSystems = new Dictionary<Vector2Int, SnowCellInfo>();

	private Queue<GameObject> snowSystemPool = new Queue<GameObject>();

	private Vector2Int lastPlayerGridPos;

	private Vector3 playerVelocity;

	private Vector3 lastPlayerPosition;

	private void Start()
	{
		if (player == null)
		{
			FindPlayer();
		}
		lastPlayerPosition = player.position;
		InitializePool();
		UpdateSnowGrid();
		lastPlayerGridPos = GetGridPosition(player.position);
	}

	private void FindPlayer()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			player = gameObject.transform;
			return;
		}
		Debug.LogWarning("No object with 'Player' tag found. Falling back to main camera.");
		player = Camera.main.transform;
	}

	private void InitializePool()
	{
		for (int i = 0; i < initialPoolSize; i++)
		{
			GameObject gameObject = Object.Instantiate(snowParticlePrefab, Vector3.zero, Quaternion.identity);
			SetupParticleSystem(gameObject, 0f);
			gameObject.transform.parent = base.transform;
			gameObject.SetActive(value: false);
			snowSystemPool.Enqueue(gameObject);
		}
	}

	private void SetupParticleSystem(GameObject snowObj, float initialVisibility)
	{
		ParticleSystem component = snowObj.GetComponent<ParticleSystem>();
		if (component != null)
		{
			ParticleSystem.MainModule main = component.main;
			ParticleSystem.EmissionModule emission = component.emission;
			emission.enabled = true;
			ParticleSystem.MinMaxGradient startColor = main.startColor;
			Color color = startColor.color;
			color.a = initialVisibility;
			startColor.color = color;
			main.startColor = startColor;
		}
	}

	private GameObject GetSnowSystemFromPool(Vector3 position)
	{
		if (snowSystemPool.Count > 0)
		{
			GameObject gameObject = snowSystemPool.Dequeue();
			gameObject.transform.position = position;
			PrewarmParticleSystem(gameObject);
			gameObject.SetActive(value: true);
			return gameObject;
		}
		if (activeSnowSystems.Count + snowSystemPool.Count < maxPoolSize)
		{
			GameObject gameObject2 = Object.Instantiate(snowParticlePrefab, position, Quaternion.identity);
			gameObject2.transform.parent = base.transform;
			PrewarmParticleSystem(gameObject2);
			gameObject2.SetActive(value: true);
			return gameObject2;
		}
		return null;
	}

	private void PrewarmParticleSystem(GameObject snowObj)
	{
		ParticleSystem component = snowObj.GetComponent<ParticleSystem>();
		if (component != null)
		{
			component.Stop();
			component.Clear();
			component.Simulate(prewarmTime, withChildren: true, restart: true);
			component.Play();
		}
	}

	private void ReturnSnowSystemToPool(GameObject snowObj)
	{
		ParticleSystem component = snowObj.GetComponent<ParticleSystem>();
		if (component != null)
		{
			component.Stop();
			component.Clear();
		}
		snowObj.SetActive(value: false);
		snowSystemPool.Enqueue(snowObj);
	}

	private void Update()
	{
		playerVelocity = Vector3.Lerp(playerVelocity, (player.position - lastPlayerPosition) / Time.deltaTime, Time.deltaTime * 5f);
		lastPlayerPosition = player.position;
		Vector2Int gridPosition = GetGridPosition(player.position);
		if (gridPosition != lastPlayerGridPos || playerVelocity.magnitude > 2f)
		{
			UpdateSnowGrid();
			lastPlayerGridPos = gridPosition;
		}
		UpdateCellVisibility();
	}

	private void UpdateCellVisibility()
	{
		List<Vector2Int> list = new List<Vector2Int>();
		foreach (KeyValuePair<Vector2Int, SnowCellInfo> activeSnowSystem in activeSnowSystems)
		{
			Vector2Int key = activeSnowSystem.Key;
			SnowCellInfo value = activeSnowSystem.Value;
			ParticleSystem component = value.snowObject.GetComponent<ParticleSystem>();
			if (!(component != null))
			{
				continue;
			}
			ParticleSystem.MainModule main = component.main;
			ParticleSystem.MinMaxGradient startColor = main.startColor;
			Color color = startColor.color;
			if (value.markedForRemoval)
			{
				value.visibilityLevel = Mathf.Max(0f, value.visibilityLevel - Time.deltaTime / fadeOutTime);
				if (value.visibilityLevel <= 0.01f)
				{
					ReturnSnowSystemToPool(value.snowObject);
					list.Add(key);
				}
			}
			else
			{
				value.visibilityLevel = Mathf.Min(1f, value.visibilityLevel + Time.deltaTime / fadeInTime);
			}
			color.a = value.visibilityLevel;
			startColor.color = color;
			main.startColor = startColor;
		}
		foreach (Vector2Int item in list)
		{
			activeSnowSystems.Remove(item);
		}
	}

	private Vector2Int GetGridPosition(Vector3 worldPos)
	{
		return new Vector2Int(Mathf.FloorToInt(worldPos.x / gridSize), Mathf.FloorToInt(worldPos.z / gridSize));
	}

	private Vector3 GetWorldPosition(Vector2Int gridPos)
	{
		Vector3 position = new Vector3((float)gridPos.x * gridSize + gridSize / 2f, 0f, (float)gridPos.y * gridSize + gridSize / 2f);
		float properHeightAt = GetProperHeightAt(position);
		return new Vector3(position.x, properHeightAt, position.z);
	}

	private float GetProperHeightAt(Vector3 position)
	{
		if (Physics.Raycast(new Vector3(position.x, player.position.y + raycastDistance, position.z), Vector3.down, out var hitInfo, raycastDistance * 2f, terrainLayer))
		{
			float y = hitInfo.point.y;
			if (y >= minSnowHeight && y <= maxSnowHeight)
			{
				return y + heightAbovePlayer;
			}
		}
		return player.position.y + heightAbovePlayer;
	}

	private void UpdateSnowGrid()
	{
		Vector2Int gridPosition = GetGridPosition(player.position);
		HashSet<Vector2Int> hashSet = new HashSet<Vector2Int>();
		Vector2 vector = new Vector2(playerVelocity.x, playerVelocity.z).normalized * playerVelocity.magnitude * (playerVelocityInfluence / 100f);
		Vector3 worldPos = player.position + new Vector3(vector.x, 0f, vector.y);
		Vector2Int gridPosition2 = GetGridPosition(worldPos);
		int num = Mathf.CeilToInt(activationDistance / gridSize);
		for (int i = -num; i <= num; i++)
		{
			for (int j = -num; j <= num; j++)
			{
				Vector2Int vector2Int = new Vector2Int(gridPosition.x + i, gridPosition.y + j);
				if (Vector2Int.Distance(vector2Int, gridPosition) * gridSize <= activationDistance)
				{
					hashSet.Add(vector2Int);
				}
			}
		}
		if (playerVelocity.magnitude > 2f)
		{
			float num2 = activationDistance * predictionMultiplier;
			num = Mathf.CeilToInt(num2 / gridSize);
			for (int k = -num; k <= num; k++)
			{
				for (int l = -num; l <= num; l++)
				{
					Vector2Int vector2Int2 = new Vector2Int(gridPosition2.x + k, gridPosition2.y + l);
					if (!hashSet.Contains(vector2Int2))
					{
						float num3 = Vector2Int.Distance(vector2Int2, gridPosition) * gridSize;
						float num4 = Vector2Int.Distance(vector2Int2, gridPosition2) * gridSize;
						if (num3 <= num2 && num4 <= activationDistance && num3 > activationDistance)
						{
							hashSet.Add(vector2Int2);
						}
					}
				}
			}
		}
		foreach (Vector2Int item in hashSet)
		{
			if (!activeSnowSystems.ContainsKey(item))
			{
				Vector3 worldPosition = GetWorldPosition(item);
				GameObject snowSystemFromPool = GetSnowSystemFromPool(worldPosition);
				if (!(snowSystemFromPool == null))
				{
					activeSnowSystems.Add(item, new SnowCellInfo(snowSystemFromPool));
				}
			}
			else if (activeSnowSystems[item].markedForRemoval)
			{
				activeSnowSystems[item].markedForRemoval = false;
			}
			else
			{
				Vector3 worldPosition2 = GetWorldPosition(item);
				activeSnowSystems[item].snowObject.transform.position = worldPosition2;
			}
		}
		foreach (KeyValuePair<Vector2Int, SnowCellInfo> activeSnowSystem in activeSnowSystems)
		{
			Vector2Int key = activeSnowSystem.Key;
			if (!hashSet.Contains(key) && !activeSnowSystem.Value.markedForRemoval && Vector2Int.Distance(key, gridPosition) * gridSize > deactivationDistance)
			{
				activeSnowSystem.Value.markedForRemoval = true;
			}
		}
	}
}
