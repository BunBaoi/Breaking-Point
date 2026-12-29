using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.InputSystem.LowLevel;

public class GamepadCursor : MonoBehaviour
{
    public Image virtualMouseUIImage;

    private VirtualMouseInput virtualMouseInput;

    public InputActionReference stickAction;

    [Header("Cursor Boundaries")]

    [SerializeField, Min(0f)]
    private float cursorEdgePadding = 10f;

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

        // NEW: Do not modify inputs if the virtual mouse
        // component is disabled.
        if (!virtualMouseInput.isActiveAndEnabled)
        {
            virtualMouseUIImage.enabled = false;
            return;
        }

        // NEW: Make sure the virtual mouse exists in the Input System.
        Mouse virtualMouse = virtualMouseInput.virtualMouse;

        if (virtualMouse == null || !virtualMouse.added)
        {
            virtualMouseUIImage.enabled = false;
            return;
        }

        bool isUsingController =
            KeyBindingManager.Instance.IsUsingController();

        bool isCursorUnlocked =
            Cursor.lockState != CursorLockMode.Locked;

        bool showCursor =
            isUsingController && isCursorUnlocked;

        virtualMouseUIImage.enabled = showCursor;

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

        if (!showCursor)
        {
            return;
        }

        // Keep your existing controller click functionality.
        InputAction virtualClickAction =
            virtualMouseInput.leftButtonAction.action;

        if (virtualClickAction != null &&
            !virtualClickAction.enabled)
        {
            virtualClickAction.Enable();
        }

        // Only access an active EventSystem.
        if (EventSystem.current != null &&
            EventSystem.current.isActiveAndEnabled)
        {
            InputSystemUIInputModule uiInputModule =
                EventSystem.current.currentInputModule
                as InputSystemUIInputModule;

            if (uiInputModule != null &&
                uiInputModule.isActiveAndEnabled &&
                uiInputModule.leftClick != null)
            {
                InputAction uiClickAction =
                    uiInputModule.leftClick.action;

                if (uiClickAction != null &&
                    !uiClickAction.enabled)
                {
                    uiClickAction.Enable();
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

        // Read the actual virtual mouse position.
        Vector2 screenPosition =
            virtualMouse.position.ReadValue();

        // Get the visible game and Canvas boundaries.
        Rect canvasBounds = canvas.pixelRect;

        float minX = Mathf.Max(0f, canvasBounds.xMin);
        float maxX = Mathf.Min(Screen.width - 1f, canvasBounds.xMax);

        float minY = Mathf.Max(0f, canvasBounds.yMin);
        float maxY = Mathf.Min(Screen.height - 1f, canvasBounds.yMax);

        if (maxX < minX || maxY < minY)
        {
            return;
        }

        // Prevent padding from exceeding the available area.
        float paddingX = Mathf.Min(
            cursorEdgePadding,
            (maxX - minX) * 0.5f
        );

        float paddingY = Mathf.Min(
            cursorEdgePadding,
            (maxY - minY) * 0.5f
        );

        // Clamp the virtual mouse inside the game screen.
        Vector2 clampedPosition = new Vector2(
            Mathf.Clamp(
                screenPosition.x,
                minX + paddingX,
                maxX - paddingX
            ),
            Mathf.Clamp(
                screenPosition.y,
                minY + paddingY,
                maxY - paddingY
            )
        );

        // Update the actual input position only when necessary.
        if (screenPosition != clampedPosition)
        {
            InputState.Change(
                virtualMouse.position,
                clampedPosition
            );
        }

        Camera canvasCamera =
            canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        // Keep the visual cursor aligned with the actual input position.
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect,
            clampedPosition,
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