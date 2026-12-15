using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class StartingEnvironments
{
	public static readonly IReadOnlyList<StartingEnvironmentOption> Options = new List<StartingEnvironmentOption>
	{
		new StartingEnvironmentOption("back-alley-enclave", "Back-Alley Enclave", "Streets of Mayhem", "Each character in play gets +1 ATK."),
		new StartingEnvironmentOption("secret-lair", "Secret Lair", "Streets of Mayhem", "Each enemy gains 1 acceleration icon. Each hero and ally gets +1 THW."),
		new StartingEnvironmentOption("warehouse-district", "Warehouse District", "Streets of Mayhem", "Each character in play gains steady."),
		new StartingEnvironmentOption("sewer-tunnels", "Sewer Tunnels", "Streets of Mayhem", "Each character in play gains retaliate 1.")
	};

	public static StartingEnvironmentOption? Find(string? id)
	{
		return Options.FirstOrDefault((StartingEnvironmentOption o) => string.Equals(o.Id, id?.Trim(), StringComparison.OrdinalIgnoreCase));
	}
}
