using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web.Virtualization;

namespace __Blazor.MarvelChampions.Web.Client.Pages.DeckBuilder;

internal static class TypeInference
{
	public static void CreateVirtualize_0<TItem>(RenderTreeBuilder __builder, int seq, int __seq0, ICollection<TItem> __arg0, int __seq1, float __arg1, int __seq2, int __arg2, int __seq3, RenderFragment<TItem> __arg3)
	{
		__builder.OpenComponent<Virtualize<TItem>>(seq);
		__builder.AddComponentParameter(__seq0, "Items", __arg0);
		__builder.AddComponentParameter(__seq1, "ItemSize", __arg1);
		__builder.AddComponentParameter(__seq2, "OverscanCount", __arg2);
		__builder.AddComponentParameter(__seq3, "ChildContent", __arg3);
		__builder.CloseComponent();
	}
}
