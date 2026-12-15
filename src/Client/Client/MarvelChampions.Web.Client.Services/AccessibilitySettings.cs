namespace MarvelChampions.Web.Client.Services;

public class AccessibilitySettings
{
	public bool ScreenReaderEnabled { get; set; }

	public bool HighContrastMode { get; set; }

	public ContrastLevel ContrastLevel { get; set; } = ContrastLevel.Medium;

	public FontSize FontSize { get; set; } = FontSize.Medium;

	public bool ReduceMotion { get; set; }

	public ColorBlindMode ColorBlindMode { get; set; }

	public bool KeyboardNavigationEnabled { get; set; } = true;

	public bool EnhancedFocusIndicators { get; set; } = true;

	public bool SoundCuesEnabled { get; set; } = true;

	public bool VisualCuesEnabled { get; set; } = true;

	public bool SimplifiedUI { get; set; }

	public bool LargerClickTargets { get; set; }
}
