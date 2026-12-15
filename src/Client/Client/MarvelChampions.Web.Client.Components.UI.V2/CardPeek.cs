using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public sealed class CardPeek
{
	private string? _baseArt;

	private string? _stem;

	private string? _ext;

	private char _homeSide = 'a';

	private string? _trueFlip;

	private bool _noFlip;

	private string _available = "";

	private Dictionary<char, string>? _faceNames;

	public double W;

	public double H;

	private CancellationTokenSource? _press;

	public string? Art { get; private set; }

	public string? Name { get; private set; }

	public bool Wide { get; private set; }

	public double X { get; private set; }

	public double Y { get; private set; }

	public bool Pinned { get; private set; }

	public char? Side { get; private set; }

	public char Showing => Side ?? _homeSide;

	public IReadOnlyList<char> Sides
	{
		get
		{
			if (_noFlip)
			{
				return Array.Empty<char>();
			}
			if (_trueFlip != null)
			{
				return new char[2]
				{
					_homeSide,
					(_homeSide == 'a') ? 'b' : 'a'
				};
			}
			if (_available.Length < 2)
			{
				return Array.Empty<char>();
			}
			return _available.ToCharArray();
		}
	}

	public bool CanFlip => Sides.Count > 1;

	public double Viewport { get; set; }

	public bool UseRightSlot
	{
		get
		{
			if (Viewport > 0.0)
			{
				return X + W / 2.0 < Viewport / 2.0;
			}
			return false;
		}
	}

	public bool Visible => Art != null;

	public event Action? Changed;

	public string? FaceName(char side)
	{
		if (_faceNames == null || !_faceNames.TryGetValue(side, out string value))
		{
			return null;
		}
		return value;
	}

	private string? UrlForSide(char side)
	{
		if (_trueFlip != null)
		{
			if (side != _homeSide)
			{
				return _trueFlip;
			}
			return _baseArt;
		}
		if (_stem == null)
		{
			return null;
		}
		return _stem + char.ToUpperInvariant(side) + _ext;
	}

	public void ShowSide(char side)
	{
		string text = UrlForSide(side);
		if (text != null)
		{
			Side = side;
			Art = text;
			Changed?.Invoke();
		}
	}

	public void Flip()
	{
		IReadOnlyList<char> sides = Sides;
		if (sides.Count < 2)
		{
			return;
		}
		char showing = Showing;
		int num = 0;
		for (int i = 0; i < sides.Count; i++)
		{
			if (char.ToLowerInvariant(sides[i]) == char.ToLowerInvariant(showing))
			{
				num = i;
				break;
			}
		}
		ShowSide(sides[(num + 1) % sides.Count]);
	}

	public void SetFace(string? art, bool hideFlip, string? trueFlip, bool thirdSide)
	{
		_baseArt = art;
		_trueFlip = (string.IsNullOrEmpty(trueFlip) ? null : trueFlip);
		_noFlip = hideFlip && _trueFlip == null;
		Side = null;
		_stem = null;
		_ext = null;
		_homeSide = 'a';
		_available = "";
		_faceNames = null;
		if (art == null)
		{
			return;
		}
		int num = art.LastIndexOf('.');
		if (num <= 0)
		{
			return;
		}
		string text = art;
		int num2 = num;
		_ext = text.Substring(num2, text.Length - num2);
		char c = art[num - 1];
		char lower = char.ToLowerInvariant(c);
		string text2 = art.Substring(0, num - 1);
		int num3 = text2.LastIndexOfAny(new char[2] { '/', '\\' });
		string text3;
		if (num3 < 0)
		{
			text3 = text2;
		}
		else
		{
			text = text2;
			num2 = num3 + 1;
			text3 = text.Substring(num2, text.Length - num2);
		}
		string code = text3;
		bool flag = CardFaceNames.TryGet(code, out (char, string)[] faces);
		bool flag2;
		switch (lower)
		{
		case 'a':
		case 'b':
		case 'c':
			flag2 = true;
			break;
		default:
			flag2 = false;
			break;
		}
		if (flag2 || (flag && faces.Any(((char Side, string Name) f) => f.Side == lower)))
		{
			_homeSide = lower;
			_stem = text2;
			_available = (flag ? new string(faces.Select(((char Side, string Name) f) => f.Side).ToArray()) : CardSides.For(code).ToLowerInvariant());
			_faceNames = (flag ? faces.ToDictionary(((char Side, string Name) f) => f.Side, ((char Side, string Name) f) => f.Name) : null);
			if (thirdSide && !_available.Contains('c'))
			{
				_available += "c";
			}
			if (!_available.Contains(_homeSide))
			{
				_available += _homeSide;
			}
		}
	}

	public void Hover(string? art, string? name, bool wide, double x, double y, double w, double h)
	{
		if (!Pinned && art != null)
		{
			bool num = (object)art != Art && art != Art;
			Art = art;
			Name = name;
			Wide = wide;
			X = x;
			Y = y;
			W = w;
			H = h;
			if (num)
			{
				Side = null;
			}
			Changed?.Invoke();
		}
	}

	public async Task HoverElement(IJSRuntime js, ElementReference el, string? art, string? name, bool wide)
	{
		if (Pinned || art == null)
		{
			return;
		}
		try
		{
			PeekRect peekRect = await JSRuntimeExtensions.InvokeAsync<PeekRect>(js, "mcUi.rectOf", new object[1] { el });
			if (peekRect != null)
			{
				Hover(art, name, wide, peekRect.X, peekRect.Y, peekRect.W, peekRect.H);
				return;
			}
		}
		catch
		{
		}
		Hover(art, name, wide, 0.0, 0.0, 0.0, 0.0);
	}

	public async Task HoverAt(IJSRuntime js, double x, double y, string? art, string? name, bool wide)
	{
		if (Pinned || art == null)
		{
			return;
		}
		try
		{
			PeekRect peekRect = await JSRuntimeExtensions.InvokeAsync<PeekRect>(js, "mcUi.rectAround", new object[2] { x, y });
			if (peekRect != null)
			{
				Hover(art, name, wide, peekRect.X, peekRect.Y, peekRect.W, peekRect.H);
				return;
			}
		}
		catch
		{
		}
		Hover(art, name, wide, x, y, 0.0, 0.0);
	}

	public void Clear()
	{
		if (!Pinned && Art != null)
		{
			Art = null;
			Name = null;
			Changed?.Invoke();
		}
	}

	public void Pin(string? art, string? name, bool wide)
	{
		if (art != null)
		{
			if (art != _baseArt)
			{
				SetFace(art, hideFlip: false, null, thirdSide: false);
			}
			Art = art;
			Name = name;
			Wide = wide;
			Pinned = true;
			Changed?.Invoke();
		}
	}

	[JSInvokable]
	public void PinFromTap(string art, string? name, bool wide)
	{
		Pin(art, string.IsNullOrEmpty(name) ? null : name, wide);
	}

	public void Unpin()
	{
		Pinned = false;
		Art = null;
		Name = null;
		Changed?.Invoke();
	}

	public async Task BeginPress(string? art, string? name, bool wide, string? pointerType)
	{
		if (art == null || pointerType == "mouse")
		{
			return;
		}
		_press?.Cancel();
		_press = new CancellationTokenSource();
		CancellationToken token = _press.Token;
		try
		{
			await Task.Delay(380, token);
			if (!token.IsCancellationRequested)
			{
				Pin(art, name, wide);
			}
		}
		catch (TaskCanceledException)
		{
		}
	}

	public void EndPress()
	{
		_press?.Cancel();
	}
}
