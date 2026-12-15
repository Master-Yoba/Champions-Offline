using System;

namespace MarvelChampions.Web.Client.Services;

public class GameConflictException : Exception
{
	public GameConflictException(string message)
		: base(message)
	{
	}
}
