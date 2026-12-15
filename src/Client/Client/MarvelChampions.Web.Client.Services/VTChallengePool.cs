using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class VTChallengePool
{
	public int Version { get; set; }

	public string Source { get; set; } = "";

	public List<VTChallenge> Challenges { get; set; } = new List<VTChallenge>();
}
