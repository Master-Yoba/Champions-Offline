namespace MarvelChampions.Web.Client.Services;

public static class GameKeyboardShortcuts
{
	public const string Pass = "Space";

	public const string Cancel = "Escape";

	public const string Confirm = "Enter";

	public const string DrawCard = "D";

	public const string Attack = "Q";

	public const string Thwart = "W";

	public const string Defend = "E";

	public const string Recover = "R";

	public const string ChangeForm = "F";

	public const string ViewDeck = "V";

	public const string NextTarget = "Tab";

	public const string PreviousTarget = "Shift+Tab";

	public const string QuickPass = "Shift+Space";

	public const string QuickEndTurn = "Shift+Enter";

	public static string CardFromHand(int index)
	{
		return index.ToString();
	}
}
