namespace MarvelChampions.Web.Client.Services;

public class SystemAccessibilityPreferences
{
	public bool PrefersReducedMotion { get; set; }

	public bool PrefersHighContrast { get; set; }

	public string PreferredColorScheme { get; set; } = "light";
}
