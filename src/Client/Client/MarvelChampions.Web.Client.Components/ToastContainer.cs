using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components;

public class ToastContainer : ComponentBase, IDisposable
{
	private List<ToastMessage> _toasts = new List<ToastMessage>();

	private Dictionary<Guid, Timer> _timers = new Dictionary<Guid, Timer>();

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "toasts");
			__builder.AddAttribute(2, "aria-live", "polite");
			__builder.AddAttribute(3, "aria-atomic", "false");
			foreach (ToastMessage toast2 in _toasts)
			{
				Guid id = toast2.Id;
				__builder.OpenElement(4, "div");
				__builder.AddAttribute(5, "class", "toast toast--" + Tone(toast2.Type));
				__builder.AddAttribute(6, "role", "status");
				__builder.OpenComponent<Glyph>(7);
				__builder.AddComponentParameter(8, "Name", RuntimeHelpers.TypeCheck(GlyphFor(toast2.Type)));
				__builder.AddComponentParameter(9, "Size", RuntimeHelpers.TypeCheck(16));
				__builder.AddComponentParameter(10, "Class", "toast__icon");
				__builder.CloseComponent();
				__builder.AddMarkupContent(11, "\n        ");
				__builder.OpenElement(12, "div");
				__builder.AddAttribute(13, "class", "toast__body");
				if (!string.IsNullOrEmpty(toast2.Title))
				{
					__builder.OpenElement(14, "span");
					__builder.AddAttribute(15, "class", "toast__title");
					__builder.AddContent(16, toast2.Title);
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(toast2.Message))
				{
					__builder.OpenElement(17, "span");
					__builder.AddAttribute(18, "class", "toast__text");
					__builder.AddContent(19, toast2.Message);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(20, "\n        ");
				__builder.OpenElement(21, "button");
				__builder.AddAttribute(22, "type", "button");
				__builder.AddAttribute(23, "class", "toast__close");
				__builder.AddAttribute(24, "aria-label", "Dismiss");
				__builder.AddAttribute(25, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					RemoveToast(id);
				}));
				__builder.OpenComponent<Glyph>(26);
				__builder.AddComponentParameter(27, "Name", "close");
				__builder.AddComponentParameter(28, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(29, "div");
		__builder.AddAttribute(30, "class", "toast-container position-fixed top-0 end-0 p-3");
		__builder.AddAttribute(31, "style", "z-index: 1100;");
		foreach (ToastMessage toast in _toasts)
		{
			__builder.OpenElement(32, "div");
			__builder.AddAttribute(33, "class", "toast show " + GetToastClass(toast.Type));
			__builder.AddAttribute(34, "role", "alert");
			__builder.AddAttribute(35, "aria-live", "assertive");
			__builder.AddAttribute(36, "aria-atomic", "true");
			__builder.OpenElement(37, "div");
			__builder.AddAttribute(38, "class", "toast-header " + GetHeaderClass(toast.Type));
			__builder.OpenElement(39, "span");
			__builder.AddAttribute(40, "class", "me-2");
			__builder.AddContent(41, GetIcon(toast.Type));
			__builder.CloseElement();
			__builder.AddMarkupContent(42, "\n                ");
			__builder.OpenElement(43, "strong");
			__builder.AddAttribute(44, "class", "me-auto");
			__builder.AddContent(45, toast.Title);
			__builder.CloseElement();
			__builder.AddMarkupContent(46, "\n                ");
			__builder.OpenElement(47, "small");
			__builder.AddAttribute(48, "class", "text-muted");
			__builder.AddContent(49, GetTimeAgo(toast.CreatedAt));
			__builder.CloseElement();
			__builder.AddMarkupContent(50, "\n                ");
			__builder.OpenElement(51, "button");
			__builder.AddAttribute(52, "type", "button");
			__builder.AddAttribute(53, "class", "btn-close btn-close-white");
			__builder.AddAttribute(54, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				RemoveToast(toast.Id);
			}));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(55, "\n            ");
			__builder.OpenElement(56, "div");
			__builder.AddAttribute(57, "class", "toast-body");
			__builder.AddContent(58, toast.Message);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(59, "<style>\n    .toast {\n        min-width: 300px;\n        margin-bottom: 0.5rem;\n        animation: slideIn 0.3s ease-out;\n    }\n\n    .toast.hide {\n        animation: slideOut 0.3s ease-in;\n    }\n\n    @keyframes slideIn {\n        from {\n            opacity: 0;\n            transform: translateX(100%);\n        }\n        to {\n            opacity: 1;\n            transform: translateX(0);\n        }\n    }\n\n    @keyframes slideOut {\n        from {\n            opacity: 1;\n            transform: translateX(0);\n        }\n        to {\n            opacity: 0;\n            transform: translateX(100%);\n        }\n    }\n\n    .toast-success {\n        border-left: 4px solid #198754;\n    }\n\n    .toast-error {\n        border-left: 4px solid #dc3545;\n    }\n\n    .toast-warning {\n        border-left: 4px solid #ffc107;\n    }\n\n    .toast-info {\n        border-left: 4px solid #0dcaf0;\n    }\n\n    .toast-header-success {\n        background-color: rgba(25, 135, 84, 0.2);\n        color: #198754;\n    }\n\n    .toast-header-error {\n        background-color: rgba(220, 53, 69, 0.2);\n        color: #dc3545;\n    }\n\n    .toast-header-warning {\n        background-color: rgba(255, 193, 7, 0.2);\n        color: #ffc107;\n    }\n\n    .toast-header-info {\n        background-color: rgba(13, 202, 240, 0.2);\n        color: #0dcaf0;\n    }\n</style>");
	}

	protected override void OnInitialized()
	{
		ToastService.OnToastAdded += HandleToastAdded;
		ToastService.OnToastRemoved += HandleToastRemoved;
	}

	private void HandleToastAdded(ToastMessage toast)
	{
		_toasts.Add(toast);
		int dueTime = ((toast.Type == ToastType.Error) ? 8000 : 5000);
		Timer value = new Timer((object? _) =>
		{
			InvokeAsync(() =>
			{
				RemoveToast(toast.Id);
			});
		}, null, dueTime, -1);
		_timers[toast.Id] = value;
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleToastRemoved(Guid id)
	{
		RemoveToast(id);
	}

	private void RemoveToast(Guid id)
	{
		ToastMessage toastMessage = _toasts.FirstOrDefault((ToastMessage t) => t.Id == id);
		if (toastMessage != null)
		{
			_toasts.Remove(toastMessage);
			if (_timers.TryGetValue(id, out Timer value))
			{
				value.Dispose();
				_timers.Remove(id);
			}
			InvokeAsync((Action)StateHasChanged);
		}
	}

	private string GetToastClass(ToastType type)
	{
		return type switch
		{
			ToastType.Success => "toast-success bg-dark text-light",
			ToastType.Error => "toast-error bg-dark text-light",
			ToastType.Warning => "toast-warning bg-dark text-light",
			ToastType.Info => "toast-info bg-dark text-light",
			_ => "bg-dark text-light",
		};
	}

	private string GetHeaderClass(ToastType type)
	{
		return type switch
		{
			ToastType.Success => "toast-header-success",
			ToastType.Error => "toast-header-error",
			ToastType.Warning => "toast-header-warning",
			ToastType.Info => "toast-header-info",
			_ => "",
		};
	}

	private static string Tone(ToastType type)
	{
		return type switch
		{
			ToastType.Success => "ok",
			ToastType.Error => "error",
			ToastType.Warning => "warn",
			_ => "info",
		};
	}

	private static string GlyphFor(ToastType type)
	{
		return type switch
		{
			ToastType.Success => "check",
			ToastType.Error => "warning",
			ToastType.Warning => "hazard",
			_ => "info",
		};
	}

	private string GetIcon(ToastType type)
	{
		return type switch
		{
			ToastType.Success => "✔",
			ToastType.Error => "✘",
			ToastType.Warning => "⚠",
			ToastType.Info => "ℹ",
			_ => "",
		};
	}

	private string GetTimeAgo(DateTime created)
	{
		TimeSpan timeSpan = DateTime.UtcNow - created;
		if (timeSpan.TotalSeconds < 60.0)
		{
			return "just now";
		}
		if (!(timeSpan.TotalMinutes < 60.0))
		{
			return $"{(int)timeSpan.TotalHours}h ago";
		}
		return $"{(int)timeSpan.TotalMinutes}m ago";
	}

	public void Dispose()
	{
		ToastService.OnToastAdded -= HandleToastAdded;
		ToastService.OnToastRemoved -= HandleToastRemoved;
		foreach (Timer value in _timers.Values)
		{
			value.Dispose();
		}
		_timers.Clear();
	}
}
