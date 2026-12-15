using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class KeyboardGuide : ComponentBase
{
	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "keyboard-guide " + (IsVisible ? "visible" : ""));
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "guide-header");
		__builder.AddMarkupContent(4, "<h4>⌨\ufe0f Keyboard Shortcuts</h4>\n        ");
		__builder.OpenElement(5, "button");
		__builder.AddAttribute(6, "class", "close-btn");
		__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
		__builder.AddMarkupContent(8, "✕");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(9, "\n    \n    ");
		__builder.AddMarkupContent(10, "<div class=\"guide-content\"><div class=\"shortcut-section\"><h5>Actions</h5>\n            <div class=\"shortcut-row\"><span class=\"key\">Q</span>\n                <span class=\"description\">Attack</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">W</span>\n                <span class=\"description\">Thwart</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">E</span>\n                <span class=\"description\">Defend</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">R</span>\n                <span class=\"description\">Recover</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">F</span>\n                <span class=\"description\">Change Form</span></div></div>\n        \n        <div class=\"shortcut-section\"><h5>Cards</h5>\n            <div class=\"shortcut-row\"><span class=\"key\">1-9</span>\n                <span class=\"description\">Play card from hand</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">V</span>\n                <span class=\"description\">View deck</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">D</span>\n                <span class=\"description\">Draw card</span></div></div>\n        \n        <div class=\"shortcut-section\"><h5>Navigation</h5>\n            <div class=\"shortcut-row\"><span class=\"key\">Space</span>\n                <span class=\"description\">Pass/End Turn</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">Enter</span>\n                <span class=\"description\">Confirm</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">Esc</span>\n                <span class=\"description\">Cancel/Close</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">Tab</span>\n                <span class=\"description\">Next target</span></div>\n            <div class=\"shortcut-row\"><span class=\"key\">Shift+Tab</span>\n                <span class=\"description\">Previous target</span></div></div></div>\n    \n    ");
		__builder.AddMarkupContent(11, "<div class=\"guide-footer\"><small>Press <span class=\"key-inline\">?</span> to toggle this guide</small></div>");
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n\n\n");
		__builder.AddMarkupContent(13, "<style>\n    .keyboard-guide {\n        position: fixed;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%) scale(0.9);\n        background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);\n        border: 2px solid rgba(237, 29, 36, 0.5);\n        border-radius: 12px;\n        padding: 20px;\n        z-index: 3000;\n        opacity: 0;\n        visibility: hidden;\n        transition: all 0.3s ease;\n        max-width: 500px;\n        width: 90%;\n        box-shadow: 0 10px 40px rgba(0, 0, 0, 0.8);\n    }\n    \n    .keyboard-guide.visible {\n        opacity: 1;\n        visibility: visible;\n        transform: translate(-50%, -50%) scale(1);\n    }\n    \n    .guide-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 20px;\n        padding-bottom: 10px;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n    \n    .guide-header h4 {\n        margin: 0;\n        color: var(--marvel-gold);\n        font-size: 1.3rem;\n    }\n    \n    .close-btn {\n        background: transparent;\n        border: none;\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 1.2rem;\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n    \n    .close-btn:hover {\n        color: white;\n        transform: rotate(90deg);\n    }\n    \n    .guide-content {\n        display: flex;\n        gap: 30px;\n        margin-bottom: 15px;\n    }\n    \n    .shortcut-section {\n        flex: 1;\n    }\n    \n    .shortcut-section h5 {\n        color: #ED1D24;\n        font-size: 0.9rem;\n        margin-bottom: 10px;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n    }\n    \n    .shortcut-row {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        margin-bottom: 8px;\n    }\n    \n    .key {\n        background: linear-gradient(135deg, #2a2a3e, #1a1a2e);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        border-radius: 6px;\n        padding: 4px 10px;\n        font-family: monospace;\n        font-size: 0.9rem;\n        color: white;\n        min-width: 50px;\n        text-align: center;\n        box-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);\n    }\n    \n    .key-inline {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        border-radius: 4px;\n        padding: 2px 6px;\n        font-family: monospace;\n        font-size: 0.85rem;\n    }\n    \n    .description {\n        color: rgba(255, 255, 255, 0.8);\n        font-size: 0.85rem;\n    }\n    \n    .guide-footer {\n        text-align: center;\n        color: rgba(255, 255, 255, 0.5);\n        padding-top: 10px;\n        border-top: 1px solid rgba(255, 255, 255, 0.1);\n    }\n    \n    @media (max-width: 600px) {\n        .guide-content {\n            flex-direction: column;\n            gap: 20px;\n        }\n    }\n</style>");
	}

	private async Task Close()
	{
		await OnClose.InvokeAsync();
	}
}
