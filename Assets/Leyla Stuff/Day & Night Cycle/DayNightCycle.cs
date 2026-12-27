using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DayNightCycle : MonoBehaviour
{
	private enum SkyState
	{
		Sunrise = 0,
		Day = 1,
		Sunset = 2,
		Night = 3
	}

	public static DayNightCycle Instance;

	[Header("Time Settings")]
	public int day = 1;

	public int hours = 6;

	public int minutes;

	[SerializeField]
	private float realSecondsPerGameMinute = 1f;

	private float currentLightRotation;

	[Header("Light Settings")]
	[SerializeField]
	private Light directionalLight;

	[SerializeField]
	private Gradient lightColourGradient;

	[SerializeField]
	private AnimationCurve lightIntensityCurve;

	[Header("Lantern Light Settings")]
	[SerializeField]
	private LayerMask lanternLayerMask;

	[SerializeField]
	private Light[] lanternLights;

	[Header("Ambient Light Settings")]
	[SerializeField]
	private Gradient ambientColourGradient;

	[Header("Sunrise and Sunset Times")]
	[SerializeField]
	private SunriseSunsetTimes sunriseTime;

	[SerializeField]
	private SunriseSunsetTimes sunsetTime;

	[Header("Light Rotation Settings")]
	[SerializeField]
	private float sunriseRotation = -30f;

	[SerializeField]
	private float sunsetRotation = 210f;

	[SerializeField]
	private float nightRotation = 290f;

	[Header("Skybox Settings")]
	[SerializeField]
	private Material sunriseSkybox;

	[SerializeField]
	private Material daySkybox;

	[SerializeField]
	private Material sunsetSkybox;

	[SerializeField]
	private Material nightSkybox;

	[SerializeField]
	private float transitionDuration = 1f;

	[SerializeField]
	private float rotationSpeed = 1f;

	private float skyboxRotation;

	private SkyState currentSkyState;

	private SkyState targetSkyState;

	[SerializeField]
	private bool isTransitioningSkybox;

	[SerializeField]
	private float transitionTimer;

	private float exposureValue = 1f;

	[SerializeField]
	private float transitionExposure;

	[SerializeField]
	private float endingExposure = 1f;

	[Header("Fog Settings")]
	[SerializeField]
	private Color fogColorAtSunset = Color.gray;

	[SerializeField]
	private float fogDensityAtSunset = 0.5f;

	[SerializeField]
	private float fogDensityAtSunrise;

	[SerializeField]
	private float fogFadeDuration = 5f;

	private float currentFogDensity;

	private Color currentFogColor = Color.clear;

	[Header("UI")]
	[SerializeField]
	private TMP_Text timeText;

	private float timer;

	[SerializeField]
	private bool isTimeRunning = true;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (directionalLight != null)
		{
			RenderSettings.sun = directionalLight;
		}
		UpdateLighting();
		SetInitialSkyboxState();
		FindLanternLights();
	}

	private void SetInitialSkyboxState()
	{
		int num = hours * 60 + minutes;
		int num2 = sunriseTime.hour * 60 + sunriseTime.minute;
		int num3 = sunsetTime.hour * 60 + sunsetTime.minute;
		int num4 = num3 + 30;
		int num5 = num2 + 30;
		if (num < num2 || num >= num4)
		{
			currentSkyState = SkyState.Night;
			RenderSettings.skybox = nightSkybox;
		}
		else if (num >= num2 && num < num5)
		{
			currentSkyState = SkyState.Sunrise;
			RenderSettings.skybox = sunriseSkybox;
		}
		else if (num >= num5 && num < num3)
		{
			currentSkyState = SkyState.Day;
			RenderSettings.skybox = daySkybox;
		}
		else
		{
			currentSkyState = SkyState.Sunset;
			RenderSettings.skybox = sunsetSkybox;
		}
		RenderSettings.skybox.SetFloat("_Exposure", exposureValue);
		RenderSettings.skybox.SetFloat("_Rotation", skyboxRotation);
	}

	private void Start()
	{
		if (directionalLight != null)
		{
			RenderSettings.sun = directionalLight;
		}
		UpdateTimeUI();
		UpdateLighting();
		targetSkyState = SkyState.Sunrise;
		RenderSettings.skybox = sunriseSkybox;
	}

	private void Update()
	{
		if (isTimeRunning)
		{
			timer += Time.deltaTime;
			if (timer >= realSecondsPerGameMinute)
			{
				timer = 0f;
				ProgressTime();
				if (minutes % 10 == 0)
				{
					UpdateTimeUI();
				}
			}
		}
		UpdateLighting();
		HandleLanternLights();
	}

	private void HandleLanternLights()
	{
		int num = hours * 60 + minutes;
		int num2 = 450;
		int num3 = 960;
		if (num >= num3 || num < num2)
		{
			ToggleLanternLights(enable: true);
		}
		else
		{
			ToggleLanternLights(enable: false);
		}
	}

	private void FindLanternLights()
	{
		Light[] array = UnityEngine.Object.FindObjectsOfType<Light>();
		lanternLights = Array.FindAll(array, (Light light) => ((1 << light.gameObject.layer) & lanternLayerMask.value) != 0);
		if (lanternLights == null || lanternLights.Length == 0)
		{
			lanternLights = null;
		}
	}

	private void ToggleLanternLights(bool enable)
	{
		if (lanternLights == null || lanternLights.Length == 0)
		{
			return;
		}
		Light[] array = lanternLights;
		foreach (Light light in array)
		{
			if (light != null)
			{
				light.enabled = enable;
			}
		}
	}

	private void ProgressTime()
	{
		minutes++;
		if (minutes >= 60)
		{
			minutes = 0;
			hours++;
			if (hours >= 24)
			{
				hours = 0;
				day++;
			}
		}
	}

	public void UpdateLighting()
	{
		int num = hours * 60 + minutes;
		int num2 = sunriseTime.hour * 60 + sunriseTime.minute;
		int num3 = sunsetTime.hour * 60 + sunsetTime.minute;
		int num4 = num3 + 30;
		int num5 = num2 + 30;
		if (directionalLight != null)
		{
			directionalLight.color = lightColourGradient.Evaluate((float)num / 1440f);
			directionalLight.intensity = lightIntensityCurve.Evaluate((float)num / 1440f);
			float b;
			if (num < num2)
			{
				b = sunriseRotation;
			}
			else if (num < num3)
			{
				float t = Mathf.InverseLerp(num2, num3, num);
				b = Mathf.Lerp(sunriseRotation, sunsetRotation, t);
			}
			else
			{
				float t2 = Mathf.InverseLerp(num3, 1440f, num);
				b = Mathf.Lerp(sunsetRotation, nightRotation, t2);
			}
			currentLightRotation = Mathf.LerpAngle(currentLightRotation, b, Time.deltaTime * rotationSpeed);
			directionalLight.transform.rotation = Quaternion.Euler(new Vector3(currentLightRotation, 170f, 0f));
		}
		RenderSettings.ambientLight = ambientColourGradient.Evaluate((float)num / 1440f);
		if (num < num2 || num >= num4)
		{
			targetSkyState = SkyState.Night;
		}
		else if (num >= num2 && num < num5)
		{
			targetSkyState = SkyState.Sunrise;
		}
		else if (num >= num5 && num < num3)
		{
			targetSkyState = SkyState.Day;
		}
		else
		{
			targetSkyState = SkyState.Sunset;
		}
		if (targetSkyState != currentSkyState && !isTransitioningSkybox)
		{
			Debug.Log("Starting skybox transition...");
			isTransitioningSkybox = true;
			transitionTimer = 0f;
		}
		if (isTransitioningSkybox)
		{
			transitionTimer += Time.deltaTime;
			if (transitionTimer < transitionDuration / 2f)
			{
				exposureValue = Mathf.Lerp(endingExposure, transitionExposure, transitionTimer / (transitionDuration / 2f));
			}
			else if (transitionTimer >= transitionDuration / 2f && transitionTimer < transitionDuration)
			{
				if (currentSkyState != targetSkyState)
				{
					Debug.Log($"Switching skybox to: {targetSkyState}");
					switch (targetSkyState)
					{
					case SkyState.Sunrise:
						RenderSettings.skybox = sunriseSkybox;
						break;
					case SkyState.Day:
						RenderSettings.skybox = daySkybox;
						break;
					case SkyState.Sunset:
						RenderSettings.skybox = sunsetSkybox;
						break;
					case SkyState.Night:
						RenderSettings.skybox = nightSkybox;
						break;
					}
					currentSkyState = targetSkyState;
				}
				float t3 = (transitionTimer - transitionDuration / 2f) / (transitionDuration / 2f);
				exposureValue = Mathf.Lerp(transitionExposure, endingExposure, t3);
			}
			else
			{
				isTransitioningSkybox = false;
				transitionTimer = 0f;
				exposureValue = endingExposure;
				Debug.Log("Skybox transition complete.");
			}
			RenderSettings.skybox.SetFloat("_Exposure", exposureValue);
		}
		else
		{
			RenderSettings.skybox.SetFloat("_Exposure", exposureValue);
		}
		skyboxRotation += rotationSpeed * (Time.deltaTime / realSecondsPerGameMinute);
		if (skyboxRotation >= 360f)
		{
			skyboxRotation -= 360f;
		}
		RenderSettings.skybox.SetFloat("_Rotation", skyboxRotation);
		float num6 = fogFadeDuration / 60f;
		if (num >= num2 && num < num3)
		{
			float t4 = Mathf.InverseLerp(num2, (float)num2 + num6, num);
			currentFogDensity = Mathf.Lerp(fogDensityAtSunrise, fogDensityAtSunrise, t4);
			currentFogColor = Color.Lerp(Color.clear, Color.clear, t4);
		}
		else if (num >= num3 || num < num2)
		{
			float t5 = Mathf.InverseLerp(num3, (float)num3 + num6, num);
			currentFogDensity = Mathf.Lerp(fogDensityAtSunset, fogDensityAtSunset, t5);
			currentFogColor = Color.Lerp(fogColorAtSunset, fogColorAtSunset, t5);
		}
		RenderSettings.fogDensity = currentFogDensity;
		RenderSettings.fogColor = currentFogColor;
		DynamicGI.UpdateEnvironment();
	}

	public void UpdateTimeUI()
	{
		timeText.text = $"Day {day}\n{hours:00}:{minutes:00}";
	}

	public void SetTime(int newHours, int newMinutes, bool newDay)
	{
		int num = hours * 60 + minutes;
		int num2 = newHours * 60 + newMinutes;
		hours = Mathf.Clamp(newHours, 0, 23);
		minutes = Mathf.Clamp(newMinutes, 0, 59);
		if (newDay || num2 < num)
		{
			day++;
		}
		UpdateLighting();
		UpdateTimeUI();
	}

	public void StopTime()
	{
		isTimeRunning = false;
	}

	public void StartTime()
	{
		isTimeRunning = true;
	}
}
