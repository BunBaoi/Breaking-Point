using System.Collections;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.InputSystem;

public class ClimbingSystem : MonoBehaviour
{
	[Header("References")]
	public CharacterController controller;

	public Transform cameraTransform;

	public Transform leftHandTransform;

	public Transform rightHandTransform;

	private PlayerMovement playerMovement;

	private PlayerStats playerStats;

	[Header("Climbing Settings")]
	public float climbSpeed = 3f;

	public float maxClimbDistance = 4f;

	public string climbableTag = "Climbable";

	[Header("Icepick Movement")]
	public float icepickMoveSpeed = 5f;

	private Vector3 leftHandTargetPosition;

	private Vector3 rightHandTargetPosition;

	private bool leftHandMoving;

	private bool rightHandMoving;

	[Header("Climbing Animation and Feel")]
	[Tooltip("Delay in seconds after pickaxe digs in before pulling the player")]
	public float digInDelay = 0.5f;

	[Tooltip("Whether player is currently being pulled toward climb position")]
	private bool isPulling;

	[Tooltip("Screen shake intensity when pickaxe connects")]
	public float screenShakeIntensity = 0.05f;

	[Tooltip("Screen shake duration when pickaxe connects")]
	public float screenShakeDuration = 0.2f;

	private float screenShakeTimer;

	private Vector3 originalCameraPosition;

	[Header("Climbing Sounds (FMOD)")]
	public EventReference[] icepickSounds;

	private int icepickSoundIndex;

	[Header("Body Positioning")]
	[Tooltip("Vertical offset from hands to position the body. Positive values position the body below the hands")]
	public float bodyPositionOffset = 1.5f;

	[Header("Initial Climbing Response")]
	[Tooltip("Initial snap percentage toward target when first attaching")]
	public float initialSnapPercentage = 0.3f;

	[Tooltip("Distance to stop short of pick to prevent overshooting")]
	public float targetOffsetDistance = 0.2f;

	[Header("Energy Settings")]
	public float climbingEnergyDrainRate = 1f;

	public float lowEnergyClimbSpeedMultiplier = 0.5f;

	public float lowEnergyThreshold = 20f;

	[Header("Climbing Feel Settings")]
	public float upwardBias = 0.1f;

	[Header("Pickaxe Animation Settings")]
	[Tooltip("Starting rotation angle on X axis when moving icepick")]
	public float startRotationX = -45f;

	[Tooltip("Ending rotation angle on X axis when 'digging in'")]
	public float endRotationX = 30f;

	[Tooltip("Speed of the digging in animation")]
	public float digInSpeed = 8f;

	[Tooltip("Whether to animate the entire hand or just the pickaxe")]
	public bool animateEntireHand;

	[Header("Input Actions")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string leftGrabActionName = "LeftGrab";

	[SerializeField]
	private string rightGrabActionName = "RightGrab";

	private InputAction leftGrab;

	private InputAction rightGrab;

	private bool leftHandAttached;

	private bool rightHandAttached;

	private Vector3 leftHandPosition;

	private Vector3 rightHandPosition;

	private Vector3 leftHandOriginalLocalPos;

	private Vector3 rightHandOriginalLocalPos;

	private Transform leftPickaxeTransform;

	private Transform rightPickaxeTransform;

	private Quaternion leftPickaxeOriginalRotation;

	private Quaternion rightPickaxeOriginalRotation;

	private bool leftPickaxeDiggingIn;

	private bool rightPickaxeDiggingIn;

	private float leftDigInProgress;

	private float rightDigInProgress;

	public bool isActivelyClimbing;

	public bool isFirstClimbFrame;

	private bool leftSoundPlayed;

	private bool rightSoundPlayed;

    private bool hasInitialized;

    private void Awake()
	{
		if (inputActions == null)
		{
			inputActions = Resources.Load<InputActionAsset>("Keybinds/PlayerInputs");
			if (inputActions == null)
			{
				Debug.LogError("PlayerInputs asset not found in Resources/Keybinds folder!");
			}
		}
	}

	private void Start()
	{
		playerMovement = GetComponent<PlayerMovement>();
		playerStats = GetComponent<PlayerStats>();
		if (!playerStats)
		{
			Debug.LogWarning("PlayerStats component not found. Energy drain while climbing will not work.");
		}
		if (!controller)
		{
			controller = GetComponent<CharacterController>();
			if (!controller)
			{
				Debug.LogError("No CharacterController found on the player!");
				base.enabled = false;
				return;
			}
		}
		if (!cameraTransform)
		{
			Camera main = Camera.main;
			if (!main)
			{
				Debug.LogError("No camera reference found!");
				base.enabled = false;
				return;
			}
			cameraTransform = main.transform;
		}
		leftHandOriginalLocalPos = leftHandTransform.localPosition;
		rightHandOriginalLocalPos = rightHandTransform.localPosition;
		FindAndStorePickaxeReferences();

        hasInitialized = true;

        SetupInputActions();
	}

	private void FindAndStorePickaxeReferences()
	{
		if (leftHandTransform != null && leftHandTransform.childCount > 0)
		{
			leftPickaxeTransform = (animateEntireHand ? leftHandTransform : leftHandTransform.GetChild(0));
			if (leftPickaxeTransform != null)
			{
				leftPickaxeOriginalRotation = leftPickaxeTransform.localRotation;
			}
		}
		if (rightHandTransform != null && rightHandTransform.childCount > 0)
		{
			rightPickaxeTransform = (animateEntireHand ? rightHandTransform : rightHandTransform.GetChild(0));
			if (rightPickaxeTransform != null)
			{
				rightPickaxeOriginalRotation = rightPickaxeTransform.localRotation;
			}
		}
	}

	private void ApplyScreenShake()
	{
		if (screenShakeTimer > 0f)
		{
			if (screenShakeTimer == screenShakeDuration)
			{
				originalCameraPosition = cameraTransform.localPosition;
			}
			float num = screenShakeIntensity * (screenShakeTimer / screenShakeDuration);
			Vector3 vector = new Vector3(Random.Range(0f - num, num), Random.Range(0f - num, num), 0f);
			cameraTransform.localPosition = originalCameraPosition + vector;
			screenShakeTimer -= Time.deltaTime;
			if (screenShakeTimer <= 0f)
			{
				cameraTransform.localPosition = originalCameraPosition;
			}
		}
	}

    private void OnLeftGrabPerformed(InputAction.CallbackContext context)
    {
        AttachIcepick(isLeftHand: true);
    }

    private void OnRightGrabPerformed(InputAction.CallbackContext context)
    {
        AttachIcepick(isLeftHand: false);
    }

    private void OnLeftGrabCanceled(InputAction.CallbackContext context)
    {
        DetachIcepick(isLeftHand: true);
    }

    private void OnRightGrabCanceled(InputAction.CallbackContext context)
    {
        DetachIcepick(isLeftHand: false);
    }

    private void SetupInputActions()
    {
        if (inputActions == null)
        {
            return;
        }

        leftGrab = inputActions.FindAction(leftGrabActionName);
        rightGrab = inputActions.FindAction(rightGrabActionName);

        if (leftGrab != null)
        {
            // Prevent duplicate subscriptions.
            leftGrab.performed -= OnLeftGrabPerformed;
            leftGrab.canceled -= OnLeftGrabCanceled;

            leftGrab.performed += OnLeftGrabPerformed;
            leftGrab.canceled += OnLeftGrabCanceled;

            leftGrab.Enable();
        }

        if (rightGrab != null)
        {
            // Prevent duplicate subscriptions.
            rightGrab.performed -= OnRightGrabPerformed;
            rightGrab.canceled -= OnRightGrabCanceled;

            rightGrab.performed += OnRightGrabPerformed;
            rightGrab.canceled += OnRightGrabCanceled;

            rightGrab.Enable();
        }
    }

    private void FixedUpdate()
	{
		if (IsClimbing())
		{
			if (((leftHandAttached && !leftHandMoving) || (rightHandAttached && !rightHandMoving)) && isPulling)
			{
				DirectClimbToIcepicks();
				DrainEnergyWhileClimbing();
			}
			if (isFirstClimbFrame)
			{
				isFirstClimbFrame = false;
			}
		}
	}

	private void Update()
	{
		UpdateHandVisuals();
		UpdatePickaxeRotations();
		ApplyScreenShake();
	}

	private void UpdatePickaxeRotations()
	{
		if ((leftHandAttached && leftPickaxeTransform == null && leftHandTransform != null && leftHandTransform.childCount > 0) || (rightHandAttached && rightPickaxeTransform == null && rightHandTransform != null && rightHandTransform.childCount > 0))
		{
			FindAndStorePickaxeReferences();
		}
		if (leftHandAttached && leftPickaxeTransform != null)
		{
			if (leftPickaxeOriginalRotation == Quaternion.identity)
			{
				leftPickaxeOriginalRotation = leftPickaxeTransform.localRotation;
			}
			if (leftHandMoving)
			{
				Quaternion localRotation = Quaternion.Euler(startRotationX, 0f, 0f) * leftPickaxeOriginalRotation;
				leftPickaxeTransform.localRotation = localRotation;
				leftDigInProgress = 0f;
				leftPickaxeDiggingIn = false;
				leftSoundPlayed = false;
			}
			else if (leftHandAttached)
			{
				if (!leftPickaxeDiggingIn)
				{
					leftPickaxeDiggingIn = true;
				}
				if (leftPickaxeDiggingIn && leftDigInProgress < 1f)
				{
					leftDigInProgress = Mathf.Min(leftDigInProgress + Time.deltaTime * digInSpeed, 1f);
					Quaternion localRotation2 = Quaternion.Euler(Mathf.Lerp(startRotationX, endRotationX, leftDigInProgress), 0f, 0f) * leftPickaxeOriginalRotation;
					leftPickaxeTransform.localRotation = localRotation2;
					if (leftDigInProgress >= 0.95f && !leftSoundPlayed)
					{
						PlayIcepickSound();
						leftSoundPlayed = true;
						StartCoroutine(StartPulling(digInDelay));
					}
				}
			}
		}
		else if (leftPickaxeTransform != null && leftPickaxeOriginalRotation != Quaternion.identity)
		{
			leftPickaxeTransform.localRotation = leftPickaxeOriginalRotation;
			leftDigInProgress = 0f;
			leftPickaxeDiggingIn = false;
			leftSoundPlayed = false;
		}
		if (rightHandAttached && rightPickaxeTransform != null)
		{
			if (rightPickaxeOriginalRotation == Quaternion.identity)
			{
				rightPickaxeOriginalRotation = rightPickaxeTransform.localRotation;
			}
			if (rightHandMoving)
			{
				Quaternion localRotation3 = Quaternion.Euler(startRotationX, 0f, 0f) * rightPickaxeOriginalRotation;
				rightPickaxeTransform.localRotation = localRotation3;
				rightDigInProgress = 0f;
				rightPickaxeDiggingIn = false;
				rightSoundPlayed = false;
			}
			else
			{
				if (!rightHandAttached)
				{
					return;
				}
				if (!rightPickaxeDiggingIn)
				{
					rightPickaxeDiggingIn = true;
				}
				if (rightPickaxeDiggingIn && rightDigInProgress < 1f)
				{
					rightDigInProgress = Mathf.Min(rightDigInProgress + Time.deltaTime * digInSpeed, 1f);
					Quaternion localRotation4 = Quaternion.Euler(Mathf.Lerp(startRotationX, endRotationX, rightDigInProgress), 0f, 0f) * rightPickaxeOriginalRotation;
					rightPickaxeTransform.localRotation = localRotation4;
					if (rightDigInProgress >= 0.95f && !rightSoundPlayed)
					{
						PlayIcepickSound();
						rightSoundPlayed = true;
						StartCoroutine(StartPulling(digInDelay));
					}
				}
			}
		}
		else if (rightPickaxeTransform != null && rightPickaxeOriginalRotation != Quaternion.identity)
		{
			rightPickaxeTransform.localRotation = rightPickaxeOriginalRotation;
			rightDigInProgress = 0f;
			rightPickaxeDiggingIn = false;
			rightSoundPlayed = false;
		}
	}

	private IEnumerator StartPulling(float delay)
	{
		yield return new WaitForSeconds(delay);
		isPulling = true;
	}

	private void DrainEnergyWhileClimbing()
	{
		if (playerStats != null && isActivelyClimbing)
		{
			playerStats.DrainEnergy(climbingEnergyDrainRate * Time.deltaTime);
			if (Time.frameCount % 60 == 0)
			{
				Debug.Log($"Climbing energy consumption: {climbingEnergyDrainRate} per second");
			}
		}
	}

	private void AttachIcepick(bool isLeftHand)
	{
		if ((isLeftHand && leftHandAttached && leftHandMoving) || (!isLeftHand && rightHandAttached && rightHandMoving))
		{
			return;
		}
		if ((isLeftHand && leftPickaxeTransform == null && leftHandTransform != null && leftHandTransform.childCount > 0) || (!isLeftHand && rightPickaxeTransform == null && rightHandTransform != null && rightHandTransform.childCount > 0))
		{
			FindAndStorePickaxeReferences();
		}
		if (!Physics.Raycast(new Ray(cameraTransform.position, cameraTransform.forward), out var hitInfo, maxClimbDistance) || !hitInfo.collider.CompareTag(climbableTag))
		{
			return;
		}
		Transform transform = (isLeftHand ? leftHandTransform : rightHandTransform);
		Transform transform2 = FindIcepickTip(transform);
		if (transform2 != null)
		{
			Vector3 vector = transform2.position - transform.position;
			Vector3 vector2 = hitInfo.point - vector;
			if (isLeftHand)
			{
				leftHandTargetPosition = vector2;
				leftHandMoving = true;
				leftHandAttached = true;
			}
			else
			{
				rightHandTargetPosition = vector2;
				rightHandMoving = true;
				rightHandAttached = true;
			}
			Debug.DrawLine(transform.position, hitInfo.point, Color.red, 1f);
			Debug.DrawRay(hitInfo.point, hitInfo.normal, Color.blue, 1f);
			if (IsClimbing() && !isActivelyClimbing)
			{
				playerMovement.SetMovementState(state: false);
				playerMovement.SetApplyGravity(apply: false);
				isActivelyClimbing = true;
				isFirstClimbFrame = true;
				if (playerStats != null)
				{
					playerStats.stateOfPlayer = PlayerStats.PlayerStatus.RClimbing;
				}
				Debug.Log("Started climbing");
			}
		}
		else
		{
			Debug.LogWarning("No icepick tip found for " + (isLeftHand ? "left" : "right") + " hand");
			if (isLeftHand)
			{
				leftHandTargetPosition = hitInfo.point;
				leftHandMoving = true;
				leftHandAttached = true;
			}
			else
			{
				rightHandTargetPosition = hitInfo.point;
				rightHandMoving = true;
				rightHandAttached = true;
			}
		}
	}

	private Transform FindIcepickTip(Transform handTransform)
	{
		if (handTransform == null || handTransform.childCount == 0)
		{
			return null;
		}
		Transform transform = null;
		if (handTransform.childCount > 0)
		{
			transform = handTransform.GetChild(0);
		}
		if (transform == null)
		{
			return null;
		}
		Transform transform2 = transform.Find("IcepickTip");
		if (transform2 != null)
		{
			return transform2;
		}
		Transform transform3 = transform.Find("IcepickHinge");
		if (transform3 != null)
		{
			Transform transform4 = transform3.Find("IcepickTip");
			if (transform4 != null)
			{
				return transform4;
			}
			foreach (Transform item in transform3)
			{
				if (item.GetComponent<Collider>() != null)
				{
					return item;
				}
			}
		}
		Transform[] componentsInChildren = transform.GetComponentsInChildren<Transform>();
		foreach (Transform transform6 in componentsInChildren)
		{
			if (transform6.name.Contains("Tip") || transform6.name.Contains("Point") || transform6.name.Contains("End"))
			{
				return transform6;
			}
		}
		MeshRenderer componentInChildren = transform.GetComponentInChildren<MeshRenderer>();
		if (componentInChildren != null)
		{
			GameObject obj = new GameObject("TempTip");
			obj.transform.position = componentInChildren.bounds.center + componentInChildren.bounds.extents.z * transform.forward;
			obj.transform.SetParent(transform);
			return obj.transform;
		}
		return null;
	}

	private Vector3 GetCurrentTargetPosition()
	{
		Vector3 zero = Vector3.zero;
		int num = 0;
		if (leftHandAttached && !leftHandMoving)
		{
			zero += leftHandPosition;
			num++;
		}
		if (rightHandAttached && !rightHandMoving)
		{
			zero += rightHandPosition;
			num++;
		}
		if (num > 0)
		{
			zero /= (float)num;
			zero.y -= bodyPositionOffset;
		}
		return zero;
	}

	private void PerformInitialSnap()
	{
		Vector3 currentTargetPosition = GetCurrentTargetPosition();
		if (!(currentTargetPosition != Vector3.zero))
		{
			return;
		}
		Vector3 vector = currentTargetPosition - base.transform.position;
		if (vector.magnitude > 0.2f)
		{
			Vector3 motion = vector * initialSnapPercentage;
			float num = 0.5f;
			if (motion.magnitude > num)
			{
				motion = motion.normalized * num;
			}
			controller.Move(motion);
			Debug.Log($"Initial snap applied: {motion.magnitude} meters");
		}
	}

	private void DetachIcepick(bool isLeftHand)
	{
        // Prevent climbing using destroyed or missing references.
        if (this == null ||
            !isActiveAndEnabled ||
            cameraTransform == null ||
            playerMovement == null ||
            controller == null)
        {
            return;
        }

        if (playerStats != null && !playerStats.IsAlive)
        {
            return;
        }

        if (isLeftHand && leftHandTransform == null)
        {
            return;
        }

        if (!isLeftHand && rightHandTransform == null)
        {
            return;
        }
        if (isLeftHand)
		{
			leftHandAttached = false;
			leftHandMoving = false;
		}
		else
		{
			rightHandAttached = false;
			rightHandMoving = false;
		}
		if (!leftHandAttached && !rightHandAttached)
		{
			isPulling = false;
		}
		if (!IsClimbing() && isActivelyClimbing)
		{
			playerMovement.SetMovementState(state: true);
			playerMovement.SetApplyGravity(apply: true);
			isActivelyClimbing = false;
			if (playerStats != null)
			{
				playerStats.stateOfPlayer = PlayerStats.PlayerStatus.FreeRoam;
			}
			Debug.Log("Stopped climbing");
		}
	}

	private void DetachAllIcepicks()
	{
		leftHandAttached = false;
		leftHandMoving = false;
		rightHandAttached = false;
		rightHandMoving = false;
		isPulling = false;
		playerMovement.SetMovementState(state: true);
		playerMovement.SetApplyGravity(apply: true);
		isActivelyClimbing = false;
		if (playerStats != null)
		{
			playerStats.stateOfPlayer = PlayerStats.PlayerStatus.FreeRoam;
		}
	}

	private bool IsClimbing()
	{
		if (!leftHandAttached)
		{
			return rightHandAttached;
		}
		return true;
	}

	private void DirectClimbToIcepicks()
	{
		Vector3 currentTargetPosition = GetCurrentTargetPosition();
		if (!(currentTargetPosition != Vector3.zero))
		{
			return;
		}
		Vector3 vector = currentTargetPosition - base.transform.position;
		float magnitude = vector.magnitude;
		if (magnitude > 0.1f)
		{
			Vector3 vector2 = currentTargetPosition;
			if (magnitude < 1f)
			{
				vector2 = Vector3.Lerp(base.transform.position, currentTargetPosition, (magnitude - targetOffsetDistance) / magnitude);
				if ((vector2 - base.transform.position).magnitude <= 0.05f)
				{
					isPulling = false;
					return;
				}
				vector = vector2 - base.transform.position;
				magnitude = vector.magnitude;
			}
			Vector3 normalized = vector.normalized;
			normalized.y += upwardBias;
			normalized.Normalize();
			float num = climbSpeed;
			if (playerStats != null && playerStats.GetEnergyPercentage() < lowEnergyThreshold)
			{
				num *= lowEnergyClimbSpeedMultiplier;
			}
			float num2 = Mathf.Min(num * Time.fixedDeltaTime, magnitude * 0.9f);
			Vector3 motion = normalized * num2;
			Rigidbody component = GetComponent<Rigidbody>();
			if (!(component != null) || !component.isKinematic)
			{
				controller.Move(motion);
			}
			Debug.DrawLine(base.transform.position, currentTargetPosition, Color.yellow);
			Debug.DrawRay(base.transform.position, normalized * 2f, Color.green);
		}
		else
		{
			isPulling = false;
		}
	}

	private void UpdateHandVisuals()
	{
		if (leftHandAttached)
		{
			if (leftHandMoving)
			{
				Vector3 vector = leftHandTargetPosition - leftHandTransform.position;
				float magnitude = vector.magnitude;
				if (magnitude <= 0.01f)
				{
					leftHandTransform.position = leftHandTargetPosition;
					leftHandPosition = leftHandTargetPosition;
					leftHandMoving = false;
					if (isFirstClimbFrame && !rightHandMoving)
					{
						PerformInitialSnap();
						isFirstClimbFrame = false;
					}
				}
				else
				{
					float num = Mathf.Min(icepickMoveSpeed * Time.deltaTime, magnitude);
					Vector3 vector2 = vector.normalized * num;
					leftHandTransform.position += vector2;
					leftHandPosition = leftHandTransform.position;
				}
			}
			else
			{
				leftHandTransform.position = leftHandPosition;
			}
		}
		else
		{
			leftHandTransform.localPosition = leftHandOriginalLocalPos;
		}
		if (rightHandAttached)
		{
			if (rightHandMoving)
			{
				Vector3 vector3 = rightHandTargetPosition - rightHandTransform.position;
				float magnitude2 = vector3.magnitude;
				if (magnitude2 <= 0.01f)
				{
					rightHandTransform.position = rightHandTargetPosition;
					rightHandPosition = rightHandTargetPosition;
					rightHandMoving = false;
					if (isFirstClimbFrame && !leftHandMoving)
					{
						PerformInitialSnap();
						isFirstClimbFrame = false;
					}
				}
				else
				{
					float num2 = Mathf.Min(icepickMoveSpeed * Time.deltaTime, magnitude2);
					Vector3 vector4 = vector3.normalized * num2;
					rightHandTransform.position += vector4;
					rightHandPosition = rightHandTransform.position;
				}
			}
			else
			{
				rightHandTransform.position = rightHandPosition;
			}
		}
		else
		{
			rightHandTransform.localPosition = rightHandOriginalLocalPos;
		}
	}

	public void PlayIcepickSound()
	{
		if (icepickSounds.Length != 0)
		{
			EventInstance eventInstance = RuntimeManager.CreateInstance(icepickSounds[icepickSoundIndex]);
			eventInstance.start();
			eventInstance.release();
			screenShakeTimer = screenShakeDuration;
			icepickSoundIndex = (icepickSoundIndex + 1) % icepickSounds.Length;
		}
	}

	private void OnEnable()
	{
        if (hasInitialized)
        {
            SetupInputActions();
        }
    }

    private void OnDisable()
    {
        // Unsubscribe BEFORE disabling the actions.
        if (leftGrab != null)
        {
            leftGrab.performed -= OnLeftGrabPerformed;
            leftGrab.canceled -= OnLeftGrabCanceled;

            leftGrab.Disable();
        }

        if (rightGrab != null)
        {
            rightGrab.performed -= OnRightGrabPerformed;
            rightGrab.canceled -= OnRightGrabCanceled;

            rightGrab.Disable();
        }

        if ((leftHandAttached || rightHandAttached) &&
            playerMovement != null)
        {
            DetachAllIcepicks();
        }
    }
}
