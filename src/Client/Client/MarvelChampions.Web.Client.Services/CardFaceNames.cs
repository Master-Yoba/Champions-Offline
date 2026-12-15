using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public static class CardFaceNames
{
	private static readonly Dictionary<string, (char Side, string Name)[]> Faces = new Dictionary<string, (char, string)[]> { ["10326"] = new (char, string)[5]
	{
		('a', "Moon Knight"),
		('b', "Marc Spector"),
		('c', "Mr. Knight"),
		('d', "Steven Grant"),
		('e', "Jake Lockley")
	} };

	public static bool TryGet(string code, out (char Side, string Name)[] faces)
	{
		return Faces.TryGetValue(code, out faces);
	}
}
