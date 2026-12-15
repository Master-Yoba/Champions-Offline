using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class SoundService
{
	private readonly IJSRuntime _jsRuntime;

	private bool _soundEnabled = true;

	private float _volume = 0.5f;

	public bool SoundEnabled
	{
		get
		{
			return _soundEnabled;
		}
		set
		{
			_soundEnabled = value;
			_jsRuntime.InvokeVoidAsync("soundManager.setEnabled", value);
		}
	}

	public float Volume
	{
		get
		{
			return _volume;
		}
		set
		{
			_volume = Math.Clamp(value, 0f, 1f);
			_jsRuntime.InvokeVoidAsync("soundManager.setVolume", _volume);
		}
	}

	public SoundService(IJSRuntime jsRuntime)
	{
		_jsRuntime = jsRuntime;
		InitializeAsync();
	}

	public async Task InitializeAsync()
	{
		_ = 4;
		try
		{
			await _jsRuntime.InvokeVoidAsync("soundManager.initialize");
			_soundEnabled = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "soundEnabled" }) != "false";
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "soundVolume" });
			if (!string.IsNullOrEmpty(text) && float.TryParse(text, out var result))
			{
				_volume = result;
			}
			await _jsRuntime.InvokeVoidAsync("soundManager.setEnabled", _soundEnabled);
			await _jsRuntime.InvokeVoidAsync("soundManager.setVolume", _volume);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Failed to initialize sound service: " + ex.Message);
		}
	}

	public async Task PlayCardSound()
	{
		await PlaySound("card-play");
	}

	public async Task DrawCardSound()
	{
		await PlaySound("card-draw");
	}

	public async Task ShuffleSound()
	{
		await PlaySound("shuffle");
	}

	public async Task AttackSound()
	{
		await PlaySound("attack");
	}

	public async Task DefendSound()
	{
		await PlaySound("defend");
	}

	public async Task DamageSound()
	{
		await PlaySound("damage");
	}

	public async Task ThwartSound()
	{
		await PlaySound("thwart");
	}

	public async Task HealSound()
	{
		await PlaySound("heal");
	}

	public async Task ExhaustSound()
	{
		await PlaySound("exhaust");
	}

	public async Task ReadySound()
	{
		await PlaySound("ready");
	}

	public async Task StunSound()
	{
		await PlaySound("stun");
	}

	public async Task PhaseChangeSound()
	{
		await PlaySound("phase-change");
	}

	public async Task TurnStartSound()
	{
		await PlaySound("turn-start");
	}

	public async Task VictorySound()
	{
		await PlaySound("victory");
	}

	public async Task DefeatSound()
	{
		await PlaySound("defeat");
	}

	public async Task AlertSound()
	{
		await PlaySound("alert");
	}

	public async Task ClickSound()
	{
		await PlaySound("click");
	}

	public async Task HoverSound()
	{
		await PlaySound("hover");
	}

	public async Task ErrorSound()
	{
		await PlaySound("error");
	}

	public async Task PowerUpSound()
	{
		await PlaySound("power-up");
	}

	public async Task CriticalHitSound()
	{
		await PlaySound("critical-hit");
	}

	public async Task SchemeAdvanceSound()
	{
		await PlaySound("scheme-advance");
	}

	public async Task MinionSpawnSound()
	{
		await PlaySound("minion-spawn");
	}

	public async Task BoostRevealSound()
	{
		await PlaySound("boost-reveal");
	}

	public async Task SurgeSound()
	{
		await PlaySound("surge");
	}

	public async Task StartAmbientMusic(string theme = "default")
	{
		await _jsRuntime.InvokeVoidAsync("soundManager.playAmbient", theme);
	}

	public async Task StopAmbientMusic()
	{
		await _jsRuntime.InvokeVoidAsync("soundManager.stopAmbient");
	}

	public async Task SetAmbientVolume(float volume)
	{
		await _jsRuntime.InvokeVoidAsync("soundManager.setAmbientVolume", volume);
	}

	public async Task ComboSound(int comboLevel = 1)
	{
		await PlaySound($"combo-{Math.Min(comboLevel, 5)}");
	}

	public async Task AchievementUnlockedSound()
	{
		await PlaySound("achievement");
	}

	public async Task PlayVoiceLine(string character, string situation)
	{
		await PlaySound("voice-" + character + "-" + situation);
	}

	public async Task PlaySoundSequence(params (string sound, int delayMs)[] sounds)
	{
		for (int i = 0; i < sounds.Length; i++)
		{
			var (soundName, delay) = sounds[i];
			await PlaySound(soundName);
			if (delay > 0)
			{
				await Task.Delay(delay);
			}
		}
	}

	private async Task PlaySound(string soundName)
	{
		if (!_soundEnabled)
		{
			return;
		}
		try
		{
			await _jsRuntime.InvokeVoidAsync("soundManager.play", soundName);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Failed to play sound " + soundName + ": " + ex.Message);
		}
	}

	public async Task Preload()
	{
		await _jsRuntime.InvokeVoidAsync("soundManager.preloadAll");
	}
}
