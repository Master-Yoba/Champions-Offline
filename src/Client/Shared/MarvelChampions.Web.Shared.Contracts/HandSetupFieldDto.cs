using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class HandSetupFieldDto
{
	public string Key { get; set; } = string.Empty;

	public string Label { get; set; } = string.Empty;

	public HandSetupFieldKind Kind { get; set; }

	public bool PerSeat { get; set; }

	public int FromChapter { get; set; }

	public int? UntilChapter { get; set; }

	public bool ExpertOnly { get; set; }

	public List<string> Options { get; set; } = new List<string>();

	public int Max { get; set; }

	public string? Help { get; set; }

	public bool AppliesTo(int startChapter, bool expert)
	{
		if (startChapter >= FromChapter && (!UntilChapter.HasValue || startChapter <= UntilChapter))
		{
			return !ExpertOnly | expert;
		}
		return false;
	}
}
