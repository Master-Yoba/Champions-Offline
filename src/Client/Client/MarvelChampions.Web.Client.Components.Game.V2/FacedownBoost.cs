namespace MarvelChampions.Web.Client.Components.Game.V2;

public static class FacedownBoost
{
	public static string Tip(int count)
	{
		return ((count == 1) ? "1 facedown boost card" : $"{count} facedown boost cards") + ": turned face up when this enemy next attacks or schemes, each adding its boost icons (and any boost ability) to that activation.";
	}
}
