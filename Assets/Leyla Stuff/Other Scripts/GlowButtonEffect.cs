using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class GlowButtonEffect : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
	private Vector3 originalScale;

	private TextMeshProUGUI buttonText;

	private Material textMaterial;

	[Header("Text Colors")]
	public Color defaultColor = Color.white;

	public Color hoverColor = Color.yellow;

	public Color pressedColor = Color.red;

	[Header("Glow Settings")]
	public Color defaultGlowColor = Color.white;

	public float defaultGlowPower = 0.1f;

	public Color hoverGlowColor = Color.yellow;

	public float hoverGlowPower = 0.5f;

	public Color pressedGlowColor = Color.red;

	public float pressedGlowPower = 0.7f;

	[Header("Hover Scale")]
	public float hoverScaleMultiplier = 1.2f;

	private bool isHovered;

	private void Start()
	{
		originalScale = base.transform.localScale;
		buttonText = GetComponentInChildren<TextMeshProUGUI>();
		if (buttonText != null)
		{
			textMaterial = buttonText.fontMaterial;
			ApplyState(defaultColor, defaultGlowColor, defaultGlowPower);
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (!isHovered)
		{
			base.transform.localScale = originalScale * hoverScaleMultiplier;
			ApplyState(hoverColor, hoverGlowColor, hoverGlowPower);
			isHovered = true;
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		base.transform.localScale = originalScale;
		ApplyState(defaultColor, defaultGlowColor, defaultGlowPower);
		isHovered = false;
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		ApplyState(pressedColor, pressedGlowColor, pressedGlowPower);
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		if (isHovered)
		{
			ApplyState(hoverColor, hoverGlowColor, hoverGlowPower);
		}
		else
		{
			ApplyState(defaultColor, defaultGlowColor, defaultGlowPower);
		}
	}

	private void ApplyState(Color textColor, Color glowColor, float glowPower)
	{
		if (buttonText != null && textMaterial != null)
		{
			buttonText.color = textColor;
			textMaterial.EnableKeyword("GLOW_ON");
			textMaterial.SetColor("_GlowColor", glowColor);
			textMaterial.SetFloat("_GlowPower", glowPower);
			buttonText.fontMaterial = textMaterial;
		}
	}
}
