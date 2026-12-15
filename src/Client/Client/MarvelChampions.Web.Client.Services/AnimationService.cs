using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class AnimationService
{
	private readonly IJSRuntime _jsRuntime;

	private readonly ConcurrentDictionary<string, DateTime> _activeAnimations = new ConcurrentDictionary<string, DateTime>();

	private bool _enabled = true;

	public AnimationService(IJSRuntime jsRuntime)
	{
		_jsRuntime = jsRuntime;
		InitializeAsync();
	}

	private async Task InitializeAsync()
	{
		try
		{
			_enabled = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "animationsEnabled" }) != "false";
		}
		catch
		{
			_enabled = true;
		}
	}

	public async Task SetEnabled(bool enabled)
	{
		_enabled = enabled;
		await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "animationsEnabled", enabled.ToString().ToLower());
	}

	public async Task<bool> IsEnabled()
	{
		return _enabled;
	}

	public async Task PlayCardAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "card-play-animation", 500);
		}
	}

	public async Task ShowDamagePopup(string targetElementId, int amount)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.showPopup", targetElementId, amount.ToString(), "damage-popup", 1500);
		}
	}

	public async Task ShowHealPopup(string targetElementId, int amount)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.showPopup", targetElementId, $"+{amount}", "heal-popup", 1500);
		}
	}

	public async Task ShowThwartPopup(string targetElementId, int amount)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.showPopup", targetElementId, amount.ToString(), "thwart-popup", 1500);
		}
	}

	public async Task AttackAnimation(string targetElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", targetElementId, "attack-animation", 500);
		}
	}

	public async Task ExhaustAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "exhaust-animation", 300);
		}
	}

	public async Task ReadyAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "ready-animation", 300);
		}
	}

	public async Task PhaseTransition(string phaseElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", phaseElementId, "phase-transition", 600);
		}
	}

	public async Task DrawCardAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "draw-animation", 400);
		}
	}

	public async Task BoostRevealAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "boost-reveal-animation", 600);
		}
	}

	public async Task EncounterRevealAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "encounter-reveal-animation", 500);
		}
	}

	public async Task SurgeAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "surge-animation", 800);
		}
	}

	public async Task ThreatPlacementAnimation(string schemeElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", schemeElementId, "threat-animation", 400);
		}
	}

	public async Task VictoryAnimation(string elementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", elementId, "victory-animation", 0);
		}
	}

	public async Task DefeatAnimation(string elementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", elementId, "defeat-animation", 1000);
		}
	}

	public void TrackAnimation(string animationId)
	{
		_activeAnimations[animationId] = DateTime.UtcNow;
	}

	public bool IsAnimating(string animationId)
	{
		if (_activeAnimations.TryGetValue(animationId, out var value))
		{
			if ((DateTime.UtcNow - value).TotalSeconds > 5.0)
			{
				_activeAnimations.TryRemove(animationId, out var _);
				return false;
			}
			return true;
		}
		return false;
	}

	public void ClearAnimation(string animationId)
	{
		_activeAnimations.TryRemove(animationId, out var _);
	}

	public async Task IdentityFlipAnimation(string identityElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", identityElementId, "flip-animation", 600);
		}
	}

	public async Task ResourceGenerationAnimation(string resourceElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", resourceElementId, "resource-animation", 300);
		}
	}

	public async Task StatusPulseAnimation(string statusElementId, bool start)
	{
		if (_enabled)
		{
			if (start)
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.addPersistentAnimation", statusElementId, "status-animation");
			}
			else
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.removePersistentAnimation", statusElementId, "status-animation");
			}
		}
	}

	public async Task MinionSpawnAnimation(string minionElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", minionElementId, "minion-spawn-animation", 500);
		}
	}

	public async Task SchemeAdvanceAnimation(string schemeElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", schemeElementId, "scheme-advance-animation", 400);
		}
	}

	public async Task CardHoverAnimation(string cardElementId, bool enable)
	{
		if (_enabled)
		{
			if (enable)
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.addClass", cardElementId, "card-hover");
			}
			else
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.removeClass", cardElementId, "card-hover");
			}
		}
	}

	public async Task ButtonPressAnimation(string buttonElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", buttonElementId, "button-press", 150);
		}
	}

	public async Task NotificationSlideInAnimation(string notificationElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", notificationElementId, "notification-animation", 300);
		}
	}

	public async Task VictoryBurstAnimation(string elementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", elementId, "victory-burst", 1000);
			await ShowConfettiEffect();
		}
	}

	public async Task ShowConfettiEffect()
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.showConfetti");
		}
	}

	public async Task DefeatFadeAnimation(string elementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", elementId, "defeat-fade", 1500);
		}
	}

	public async Task TurnIndicatorAnimation(string playerElementId, bool isActive)
	{
		if (_enabled)
		{
			if (isActive)
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.addPersistentAnimation", playerElementId, "turn-indicator");
			}
			else
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.removePersistentAnimation", playerElementId, "turn-indicator");
			}
		}
	}

	public async Task ComboFlashAnimation(string elementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", elementId, "combo-animation", 300);
		}
	}

	public async Task DiscardAnimation(string cardElementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", cardElementId, "discard-animation", 400);
		}
	}

	public async Task UpgradeShineAnimation(string elementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", elementId, "upgrade-animation", 1000);
		}
	}

	public async Task CrisisAlertAnimation(string elementId)
	{
		if (_enabled)
		{
			await _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", elementId, "crisis-animation", 1500);
		}
	}

	public async Task GlowPulseAnimation(string elementId, bool enable)
	{
		if (_enabled)
		{
			if (enable)
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.addPersistentAnimation", elementId, "glow-animation");
			}
			else
			{
				await _jsRuntime.InvokeVoidAsync("animationHelpers.removePersistentAnimation", elementId, "glow-animation");
			}
		}
	}

	public async Task BatchAnimate(List<(string elementId, string animationClass, int duration)> animations)
	{
		if (_enabled)
		{
			await Task.WhenAll(animations.Select(((string elementId, string animationClass, int duration) a) => _jsRuntime.InvokeVoidAsync("animationHelpers.playAnimation", a.elementId, a.animationClass, a.duration).AsTask()));
		}
	}

	public async Task SetAnimationSpeed(double speed)
	{
		await _jsRuntime.InvokeVoidAsync("animationHelpers.setAnimationSpeed", speed);
	}

	public async Task PreloadAnimations()
	{
		await _jsRuntime.InvokeVoidAsync("animationHelpers.preloadAnimations");
	}
}
