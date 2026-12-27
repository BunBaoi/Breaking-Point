using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
	private Vector3 originalScale;

	private TextMeshProUGUI buttonText;

	public Color originalColor;

	public float hoverScaleMultiplier = 1.2f;

	public Color hoverColor;

	public Color pressedColor;

	public bool isHovered;

	private void Start()
	{
		originalScale = base.transform.localScale;
		buttonText = GetComponentInChildren<TextMeshProUGUI>();
		if (buttonText != null)
		{
			originalColor = buttonText.color;
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (!isHovered)
		{
			base.transform.localScale = originalScale * hoverScaleMultiplier;
			if (buttonText != null)
			{
				buttonText.color = hoverColor;
			}
			isHovered = true;
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		base.transform.localScale = originalScale;
		if (buttonText != null)
		{
			buttonText.color = originalColor;
		}
		isHovered = false;
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (buttonText != null)
		{
			buttonText.color = pressedColor;
		}
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		if (buttonText != null)
		{
			buttonText.color = hoverColor;
		}
	}
}
