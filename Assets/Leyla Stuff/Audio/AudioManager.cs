using System;
using System.Collections;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
	[Serializable]
	public class AudioState
	{
		public string stateName;

		public EventReference musicEvent;

		public EventReference[] sfxEvents;

		public bool shouldMusicLoop;

		public bool shouldSFXLoop;
	}

	[Header("Audio States")]
	[SerializeField]
	private List<AudioState> audioStates;

	[SerializeField]
	private string initialStateName;

	private Dictionary<string, AudioState> audioStatesDictionary;

	private List<EventInstance> activeSFXInstances = new List<EventInstance>();

	private EventInstance musicInstance;

	private string currentStateName;

	public static AudioManager Instance { get; private set; }

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
		else
		{
			Instance = this;
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		}
		audioStatesDictionary = new Dictionary<string, AudioState>();
		foreach (AudioState audioState in audioStates)
		{
			audioStatesDictionary[audioState.stateName] = audioState;
		}
		ChangeState(initialStateName);
	}

	private void Update()
	{
	}

	public void ChangeState(string newStateName)
	{
		if (audioStatesDictionary.TryGetValue(newStateName, out var value))
		{
			if (!(newStateName == currentStateName))
			{
				StopCurrentAudio();
				currentStateName = newStateName;
				PlayMusic(value.musicEvent, value.shouldMusicLoop);
				PlaySFX(value.sfxEvents, value.shouldSFXLoop);
			}
		}
		else
		{
			Debug.LogWarning("State not found: " + newStateName);
		}
	}

	private void PlayMusic(EventReference musicEvent, bool shouldLoop)
	{
		if (!(musicEvent.Guid == Guid.Empty))
		{
			musicInstance = RuntimeManager.CreateInstance(musicEvent);
			musicInstance.start();
			StartCoroutine(FadeInAudio(musicInstance, 1.5f, isMusic: true));
			if (shouldLoop)
			{
				StartCoroutine(LoopAudio(musicInstance, isMusic: true));
			}
		}
	}

	private void PlaySFX(EventReference[] sfxEvents, bool shouldLoop)
	{
		for (int i = 0; i < sfxEvents.Length; i++)
		{
			EventReference eventReference = sfxEvents[i];
			if (!(eventReference.Guid == Guid.Empty))
			{
				EventInstance eventInstance = RuntimeManager.CreateInstance(eventReference);
				eventInstance.start();
				activeSFXInstances.Add(eventInstance);
				StartCoroutine(FadeInAudio(eventInstance, 1f, isMusic: false));
				if (shouldLoop)
				{
					StartCoroutine(LoopAudio(eventInstance, isMusic: false));
				}
			}
		}
	}

	private IEnumerator LoopAudio(EventInstance audioInstance, bool isMusic)
	{
		while (true)
		{
			audioInstance.getPlaybackState(out var state);
			if (state == PLAYBACK_STATE.STOPPED)
			{
				audioInstance.start();
				if (isMusic)
				{
					yield return new WaitForSeconds(0.1f);
				}
			}
			yield return null;
		}
	}

	private void StopCurrentAudio()
	{
		if (musicInstance.isValid())
		{
			StartCoroutine(FadeOutAudio(musicInstance, 2f, isMusic: true));
			musicInstance.release();
		}
		foreach (EventInstance activeSFXInstance in activeSFXInstances)
		{
			if (activeSFXInstance.isValid())
			{
				StartCoroutine(FadeOutAudio(activeSFXInstance, 2f, isMusic: false));
				activeSFXInstance.release();
			}
		}
		activeSFXInstances.Clear();
	}

	private IEnumerator FadeOutAudio(EventInstance audioInstance, float fadeDuration, bool isMusic)
	{
		float startVolume = 1f;
		float endVolume = 0f;
		float elapsedTime = 0f;
		while (elapsedTime < fadeDuration)
		{
			float volume = Mathf.Lerp(startVolume, endVolume, elapsedTime / fadeDuration);
			audioInstance.setVolume(volume);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		audioInstance.setVolume(endVolume);
	}

	private IEnumerator FadeInAudio(EventInstance audioInstance, float fadeDuration, bool isMusic)
	{
		float startVolume = 0f;
		float endVolume = 1f;
		float elapsedTime = 0f;
		audioInstance.setVolume(startVolume);
		while (elapsedTime < fadeDuration)
		{
			float volume = Mathf.Lerp(startVolume, endVolume, elapsedTime / fadeDuration);
			audioInstance.setVolume(volume);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		audioInstance.setVolume(endVolume);
	}
}
