using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class GamepadCursor : MonoBehaviour
{
    public Image virtualMouseUIImage;

    private VirtualMouseInput virtualMouseInput;

    public InputActionReference stickAction;

    private void Awake()
    {
        virtualMouseInput = GetComponent<VirtualMouseInput>();

        // Prevent the cursor image from blocking UI clicks.
        if (virtualMouseUIImage != null)
        {
            virtualMouseUIImage.raycastTarget = false;
        }
    }

    private void Update()
    {
        if (KeyBindingManager.Instance == null ||
            virtualMouseUIImage == null ||
            virtualMouseInput == null)
        {
            return;
        }

        bool isUsingController =
            KeyBindingManager.Instance.IsUsingController();

        bool isCursorUnlocked =
            Cursor.lockState != CursorLockMode.Locked;

        bool showCursor =
            isUsingController && isCursorUnlocked;

        virtualMouseUIImage.enabled = showCursor;

        // Handle controller cursor movement.
        InputAction moveAction =
            virtualMouseInput.stickAction.action;

        if (moveAction != null)
        {
            if (showCursor && !moveAction.enabled)
            {
                moveAction.Enable();
            }
            else if (!showCursor && moveAction.enabled)
            {
                moveAction.Disable();
            }
        }

        if (!showCursor || !virtualMouseInput.isActiveAndEnabled)
        {
            return;
        }

        // Check the Virtual Mouse Input's click action.
        InputAction virtualClickAction =
            virtualMouseInput.leftButtonAction.action;

        if (virtualClickAction != null &&
            !virtualClickAction.enabled)
        {
            virtualClickAction.Enable();

            Debug.Log("Virtual mouse click action re-enabled.");
        }

        // Check the EventSystem's UI click action.
        if (EventSystem.current != null)
        {
            InputSystemUIInputModule uiInputModule =
                EventSystem.current.currentInputModule
                as InputSystemUIInputModule;

            if (uiInputModule != null &&
                uiInputModule.leftClick != null)
            {
                InputAction uiClickAction =
                    uiInputModule.leftClick.action;

                if (uiClickAction != null &&
                    !uiClickAction.enabled)
                {
                    uiClickAction.Enable();

                    Debug.Log("EventSystem click action re-enabled.");
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (virtualMouseInput == null ||
            !virtualMouseInput.isActiveAndEnabled ||
            virtualMouseUIImage == null ||
            !virtualMouseUIImage.isActiveAndEnabled)
        {
            return;
        }

        Mouse virtualMouse = virtualMouseInput.virtualMouse;

        // Prevent accessing a virtual mouse that has been removed.
        if (virtualMouse == null || !virtualMouse.added)
        {
            return;
        }

        RectTransform cursorRect =
            virtualMouseUIImage.rectTransform;

        RectTransform parentRect =
            cursorRect.parent as RectTransform;

        if (parentRect == null)
        {
            return;
        }

        Canvas canvas =
            virtualMouseUIImage.GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            return;
        }

        canvas = canvas.rootCanvas;

        // Read the actual position used for hovering and clicking.
        Vector2 screenPosition =
            virtualMouse.position.ReadValue();

        Camera canvasCamera =
            canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        // Convert screen coordinates into the parent's UI coordinates.
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect,
            screenPosition,
            canvasCamera,
            out Vector2 localPosition))
        {
            cursorRect.localPosition = new Vector3(
                localPosition.x,
                localPosition.y,
                cursorRect.localPosition.z
            );
        }
    }
}