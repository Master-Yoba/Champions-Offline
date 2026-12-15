namespace MarvelChampions.Web.Shared.Contracts;

public sealed record GameProduct(string Code, string Name, ProductKind Kind, string Prefix, int LastNumber, bool InCurrent);
