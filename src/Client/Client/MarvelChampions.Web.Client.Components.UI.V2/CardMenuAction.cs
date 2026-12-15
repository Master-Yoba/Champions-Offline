using System;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public sealed record CardMenuAction(string Label, string Glyph, Func<Task> Run, string? Hint = null);
