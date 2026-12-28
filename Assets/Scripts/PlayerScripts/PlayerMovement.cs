using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour
{
	[Header("Player")]
	public QTEvent qTEvent;

	public CharacterController controller;

	private PlayerStats playerStats;

	public Camera playerCamera;

	public GameObject targetPos;

	public GameObject playerPos;

	[Header("Settings")]
	public float objectSpeed = 3f;

	public float defaultWalkSpeed = 12f;

	public float walkSpeed = 12f;

	public float sprintSpeed = 20f;

	public float gravity = -9.81f;

	public bool IsSprint;

	public float playerHeight;

	public float zoomFOV;

	public float normalFOV;

	public RawImage binocularsUI;

	[Header("Testing Purposes")]
	public bool canMove = true;

	[Header("Footstep Sounds (FMOD)")]
	public EventReference[] leftFootstepEvents;

	public EventReference[] rightFootstepEvents;

	private int leftFootstepIndex;

	private int rightFootstepIndex;

	[Header("Animator")]
	public Animator animator;

	private bool overrideAnimationSpeed;

	private float overrideSpeedValue;

	[Header("Keybinds")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string movementName = "Move";

	[SerializeField]
	private string sprintName = "Sprint";

	private InputAction movement;

	private InputAction sprint;

	private Vector3 velocity;

	private Vector2 moveInput;

	[SerializeField]
	private bool applyGravity = true;

	private bool wasGravityApplied;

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
		playerStats = GetComponent<PlayerStats>();
		movement = inputActions.FindAction(movementName);
		sprint = inputActions.FindAction(sprintName);
		playerPos = GameObject.FindWithTag("Player");
		if (movement != null)
		{
			movement.Enable();
		}
		if (sprint != null)
		{
			sprint.Enable();
		}
	}

	private void Update()
	{
		if (canMove)
		{
			HandleGroundMovement();
			HandleSprint();
		}
		UpdateAnimation();
		ApplyGravity();
		binocularZoom();
	}

	private void HandleGroundMovement()
	{
		moveInput = movement.ReadValue<Vector2>();
		Vector3 vector = base.transform.right * moveInput.x + base.transform.forward * moveInput.y;
		controller.Move(vector * walkSpeed * Time.deltaTime);
	}

	private void UpdateAnimation()
	{
		float value;
		if (overrideAnimationSpeed)
		{
			value = overrideSpeedValue;
		}
		else
		{
			value = moveInput.magnitude * (IsSprint ? 1f : 0.5f);
			if (!canMove)
			{
				value = 0f;
			}
		}
		animator.SetFloat("speed", value);
	}

	public void SetAnimationSpeedOverride(bool state, float value = 0f)
	{
		overrideAnimationSpeed = state;
		overrideSpeedValue = value;
	}

	private void ApplyGravity()
	{
		if (applyGravity)
		{
			velocity.y += gravity * Time.deltaTime;
			controller.Move(velocity * Time.deltaTime);
		}
		else
		{
			velocity.y = 0f;
		}
	}

	public void SetApplyGravity(bool apply)
	{
		applyGravity = apply;
	}

	private void HandleSprint()
	{
		if (sprint.IsPressed())
		{
			walkSpeed = sprintSpeed;
			IsSprint = true;
		}
		else
		{
			walkSpeed = defaultWalkSpeed;
			IsSprint = false;
		}
	}

	public void SetMovementState(bool state)
	{
		canMove = state;
	}

    public void PlayLeftFootstepSound()
    {
        // Play the next QTE sound if a QTE sequence is active.
        if (QTEManager.Instance != null &&
            QTEManager.Instance.TryPlayQTEAnimationSound(gameObject))
        {
            return;
        }

        // Play the normal left footstep sound.
        if (leftFootstepEvents != null && leftFootstepEvents.Length != 0)
        {
            EventInstance eventInstance =
                RuntimeManager.CreateInstance(leftFootstepEvents[leftFootstepIndex]);

            Vector3 pos = transform.position + new Vector3(0f, 0f, 0.3f);

            eventInstance.set3DAttributes(pos.To3DAttributes());
            eventInstance.start();
            eventInstance.release();

            leftFootstepIndex =
                (leftFootstepIndex + 1) % leftFootstepEvents.Length;
        }
    }

    public void PlayRightFootstepSound()
    {
        // Play the next QTE sound if a QTE sequence is active.
        if (QTEManager.Instance != null &&
            QTEManager.Instance.TryPlayQTEAnimationSound(gameObject))
        {
            return;
        }

        // Play the normal right footstep sound.
        if (rightFootstepEvents != null && rightFootstepEvents.Length != 0)
        {
            EventInstance eventInstance =
                RuntimeManager.CreateInstance(rightFootstepEvents[rightFootstepIndex]);

            Vector3 pos = transform.position + new Vector3(0f, 0f, 0.3f);

            eventInstance.set3DAttributes(pos.To3DAttributes());
            eventInstance.start();
            eventInstance.release();

            rightFootstepIndex =
                (rightFootstepIndex + 1) % rightFootstepEvents.Length;
        }
    }

    public void binocularZoom()
	{
		if (Input.GetKey(KeyCode.Z))
		{
			playerCamera.fieldOfView = zoomFOV;
			binocularsUI.enabled = true;
		}
		else
		{
			playerCamera.fieldOfView = normalFOV;
			binocularsUI.enabled = false;
		}
	}
}
