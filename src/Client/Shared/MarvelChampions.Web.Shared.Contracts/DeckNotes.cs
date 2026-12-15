using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MarvelChampions.Web.Shared.Contracts;

public static class DeckNotes
{
	public enum BlockKind
	{
		Paragraph,
		Heading,
		List
	}

	public sealed record Run(string Text, bool Bold, bool Italic, bool Underline);

	public sealed record Block(BlockKind Kind, List<List<Run>> Lines);

	public const int MaxLength = 5000;

	private static readonly string[] Marks = new string[3] { "**", "__", "*" };

	public static string? Clean(string? notes)
	{
		StringBuilder stringBuilder = new StringBuilder();
		string text = (notes ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
		foreach (char c in text)
		{
			switch (c)
			{
			case '\n':
				stringBuilder.Append(c);
				continue;
			case '\t':
				stringBuilder.Append(' ');
				continue;
			}
			if (!char.IsControl(c))
			{
				stringBuilder.Append(c);
			}
		}
		string text2 = stringBuilder.ToString().Trim();
		if (text2.Length <= 5000)
		{
			return text2;
		}
		return null;
	}

	public static List<Block> Parse(string? notes)
	{
		List<Block> list = new List<Block>();
		Block block = null;
		string[] array = (notes ?? "").Replace("\r\n", "\n").Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length == 0)
			{
				block = null;
				continue;
			}
			string text2 = HeadingText(text);
			BlockKind blockKind;
			string text3;
			if (text2 != null)
			{
				blockKind = BlockKind.Heading;
				text3 = text2;
			}
			else
			{
				string text4 = BulletText(text);
				if (text4 != null)
				{
					blockKind = BlockKind.List;
					text3 = text4;
				}
				else
				{
					blockKind = BlockKind.Paragraph;
					text3 = text;
				}
			}
			if (block == null || block.Kind != blockKind || blockKind == BlockKind.Heading)
			{
				block = new Block(blockKind, new List<List<Run>>());
				list.Add(block);
			}
			block.Lines.Add(Inline(text3));
		}
		return list;
	}

	public static string PlainText(string? notes)
	{
		return string.Join(" ", from line in Parse(notes).SelectMany((Block b) => b.Lines)
			select string.Concat(line.Select((Run r) => r.Text)).Trim());
	}

	private static string? HeadingText(string line)
	{
		int i;
		for (i = 0; i < line.Length && line[i] == '#'; i++)
		{
		}
		if (i < 1 || i > 3 || i >= line.Length - 1 || line[i] != ' ')
		{
			return null;
		}
		int num = i;
		return line.Substring(num, line.Length - num).Trim();
	}

	private static string? BulletText(string line)
	{
		bool flag = line.Length > 2;
		if (flag)
		{
			char c = line[0];
			bool flag2 = ((c == '*' || c == '-' || c == '•') ? true : false);
			flag = flag2;
		}
		if (!flag || line[1] != ' ')
		{
			return null;
		}
		return line.Substring(2, line.Length - 2).Trim();
	}

	private static List<Run> Inline(string text)
	{
		List<Run> list = new List<Run>();
		Scan(text, bold: false, italic: false, underline: false, list);
		return list;
	}

	private static void Scan(string text, bool bold, bool italic, bool underline, List<Run> runs)
	{
		StringBuilder plain = new StringBuilder();
		int num = 0;
		while (num < text.Length)
		{
			string text2 = null;
			int num2 = -1;
			string[] marks = Marks;
			foreach (string text3 in marks)
			{
				if (!((text3 == "**") & bold) && !((text3 == "*") & italic) && !((text3 == "__") & underline))
				{
					num2 = CloseOf(text, num, text3);
					if (num2 >= 0)
					{
						text2 = text3;
						break;
					}
				}
			}
			if (text2 == null)
			{
				plain.Append(text[num++]);
				continue;
			}
			Flush();
			int i = num + text2.Length;
			Scan(text.Substring(i, num2 - i), bold || text2 == "**", italic || text2 == "*", underline || text2 == "__", runs);
			num = num2 + text2.Length;
		}
		Flush();
		void Flush()
		{
			if (plain.Length != 0)
			{
				runs.Add(new Run(plain.ToString(), bold, italic, underline));
				plain.Clear();
			}
		}
	}

	private static int CloseOf(string text, int at, string mark)
	{
		if (string.CompareOrdinal(text, at, mark, 0, mark.Length) != 0)
		{
			return -1;
		}
		if (at > 0 && char.IsLetterOrDigit(text[at - 1]))
		{
			return -1;
		}
		int num = at + mark.Length;
		if (num >= text.Length || char.IsWhiteSpace(text[num]))
		{
			return -1;
		}
		for (int i = num + 1; i + mark.Length <= text.Length; i++)
		{
			if (string.CompareOrdinal(text, i, mark, 0, mark.Length) != 0)
			{
				continue;
			}
			for (; i + mark.Length < text.Length && text[i + mark.Length] == mark[0]; i++)
			{
			}
			if ((!(mark == "*") || text[i - 1] != '*' || text[num] == '*') && !char.IsWhiteSpace(text[i - 1]))
			{
				int num2 = i + mark.Length;
				if (num2 >= text.Length || !char.IsLetterOrDigit(text[num2]))
				{
					return i;
				}
			}
		}
		return -1;
	}
}
