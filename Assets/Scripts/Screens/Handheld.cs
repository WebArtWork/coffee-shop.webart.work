using System;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What a tablet and a phone have in common: the shell, the status bar, and apps with icons.</summary>
	public abstract class Handheld
	{
		protected static readonly Color Metal = new Color(0.66f, 0.67f, 0.69f);

		protected readonly UiKit Kit;
		protected RectTransform Screen;
		protected Text Clock;

		protected Handheld(UiKit kit) => Kit = kit;

		public RectTransform Body { get; protected set; }
		/// <summary>Where the page begins, from the corner of the body.</summary>
		public abstract Vector2 Page { get; }
		/// <summary>How large the page is laid out, and how much smaller it is drawn.</summary>
		public abstract Vector2 PageSize { get; }
		public virtual float PageScale => 1f;

		public abstract void AddApp(GameScreens.Place app, bool open, string badge, Action press);
		public abstract void AddPutAway(Action press);
		public void ShowTime(double hours) => UiBuilder.SetText(Clock, UiKit.Clock(hours));

		/// <summary>The edge, the bezel and the buttons of a device of any size.</summary>
		public static RectTransform Shell(UiKit kit, string name, Transform parent, float width, float height, float corner, float edge)
		{
			var body = kit.Card(name, parent, 0, 0, width, height, Metal, corner);
			Still(kit.Card("Power", body, width - 2f, height * 0.14f, 6f, height * 0.07f, Metal, 0.2f));
			Still(kit.Card("Volume", body, width - 2f, height * 0.25f, 6f, height * 0.13f, Metal, 0.2f));
			Still(kit.Card("Bezel", body, edge, edge, width - edge * 2, height - edge * 2, Palette.Ink, corner * 0.93f));
			return body;
		}

		public static void Dot(string name, Transform parent, float x, float y, float size, Color colour)
		{
			var dot = UiBuilder.Box(name, parent, Vector2.up, Vector2.up, colour);
			dot.GetComponent<Image>().sprite = UiShapes.Circle(true);
			dot.GetComponent<Image>().raycastTarget = false;
			UiKit.Place(dot, x, y, size, size);
		}

		protected static RectTransform Still(RectTransform card)
		{
			card.GetComponent<Image>().raycastTarget = false;
			return card;
		}

		/// <summary>Signal and battery, with the right edge at x.</summary>
		protected void StatusIcons(float x, float y)
		{
			Still(Kit.Card("Battery", Screen, x - 43, y, 38, 18, Palette.Ink, 0.3f));
			Still(Kit.Card("Cap", Screen, x - 4, y + 5, 4, 8, Palette.Ink, 0.1f));
			Still(Kit.Card("Inside", Screen, x - 40, y + 3, 32, 12, Palette.Oat, 0.2f));
			Still(Kit.Card("Charge", Screen, x - 39, y + 4, 24, 10, Palette.Good, 0.2f));
			for (var i = 0; i < 4; i++) Still(Kit.Card("Signal", Screen, x - 85 + i * 8, y + 13 - i * 4, 5, 5 + i * 4, Palette.Ink, 0.1f));
		}

		protected void Badge(Transform parent, string badge, float x, float y)
		{
			if (badge == "") return;
			var card = Still(Kit.Card("Badge", parent, x, y, 38, 34, Palette.Danger, 1f));
			Kit.Text(card, badge, 0, 0, 38, 34, 21, Palette.Cream, TextAnchor.MiddleCenter, true, false);
		}

		/// <summary>Small pictures of rectangles and circles, in a square of 64.</summary>
		protected void Icon(GameScreens.Place app, Transform parent, float x, float y)
		{
			var icon = Still(Kit.Card("Icon", parent, x, y, 64, 64, ColourOf(app), 0.9f));
			void Bar(float left, float top, float width, float height, Color colour, float corner = 0.2f) => Still(Kit.Card("Part", icon, left, top, width, height, colour, corner));
			switch (app)
			{
				case GameScreens.Place.Reports:
					Bar(14, 34, 9, 16, Palette.Cream);
					Bar(27, 24, 9, 26, Palette.Cream);
					Bar(40, 14, 9, 36, Palette.Cream);
					break;
				case GameScreens.Place.Alerts:
					Bar(29, 13, 7, 25, Palette.Cream);
					Bar(29, 43, 7, 7, Palette.Cream);
					break;
				case GameScreens.Place.Page:
					// The photos of the page.
					for (var i = 0; i < 4; i++) Bar(14 + i % 2 * 19, 14 + i / 2 * 19, 16, 16, Palette.Cream);
					break;
				case GameScreens.Place.Visit:
					UiKit.Star(icon, 10, 10, 44, Palette.Amber);
					break;
				case GameScreens.Place.Brand:
					UiKit.Star(icon, 10, 10, 44, Palette.Cream);
					break;
				case GameScreens.Place.Service:
					// Three switches.
					for (var i = 0; i < 3; i++)
					{
						Bar(14, 15 + i * 13, 36, 7, Palette.Cream, 0.3f);
						Bar(i == 1 ? 16 : 38, 13 + i * 13, 10, 11, Palette.Amber, 0.4f);
					}
					break;
				case GameScreens.Place.None:
					Bar(16, 29, 32, 6, Palette.Cream);
					break;
				default:
					// A cup of coffee.
					Bar(15, 25, 27, 24, Palette.Cream, 0.6f);
					Bar(44, 29, 7, 12, Palette.Cream);
					Bar(21, 12, 4, 9, Palette.Cream);
					Bar(31, 12, 4, 9, Palette.Cream);
					break;
			}
		}

		static Color ColourOf(GameScreens.Place app)
		{
			switch (app)
			{
				case GameScreens.Place.Alerts: return Palette.Danger;
				case GameScreens.Place.Reports: return Palette.Good;
				case GameScreens.Place.Page: return Palette.Amber;
				case GameScreens.Place.Brand: return Palette.Terracotta;
				case GameScreens.Place.Visit: return Palette.Ink;
				case GameScreens.Place.None: return Palette.Muted;
				default: return Palette.Brand;
			}
		}
	}

	/// <summary>The tablet of the manager and the owner: lying, with the apps on the left and the page on the right.</summary>
	public sealed class Tablet : Handheld
	{
		const float Bezel = 27f, Status = 44f, Rail = 326f;
		const float Width = Bezel * 2 + Rail + Panels.Width, Height = Bezel * 2 + Status + Panels.Height;

		float _next = Status + 118f;

		public override Vector2 Page => new Vector2(Bezel + Rail, Bezel + Status);
		public override Vector2 PageSize => new Vector2(Panels.Width, Panels.Height);

		public Tablet(UiKit kit, Transform parent, string person) : base(kit)
		{
			Body = Shell(kit, "Tablet", parent, Width, Height, 2.6f, 5f);
			Dot("Camera", Body, 11f, Height / 2f - 5f, 10f, Palette.Muted);
			Screen = kit.Card("Screen", Body, Bezel, Bezel, Width - Bezel * 2, Height - Bezel * 2, Palette.Oat);
			Clock = kit.Text(Screen, "", 24, 0, 160, Status, 23, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			StatusIcons(Screen.sizeDelta.x - 22f, 13f);
			kit.Picture(Screen, "Logo", "waiter-cloud", 22, Status + 14, 68);
			kit.Text(Screen, Catalog.ProgramName, 104, Status + 12, Rail - 114, 40, 28, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			kit.Text(Screen, person, 104, Status + 50, Rail - 114, 34, 23, Palette.Muted, TextAnchor.MiddleLeft, false, false);
		}

		public override void AddApp(GameScreens.Place app, bool open, string badge, Action press)
		{
			const float high = 84f;
			var row = Kit.Button(Screen, "", 14, _next, Rail - 28, high, UiKit.Look.Quiet, press, 25);
			row.name = "App " + app;
			row.GetComponent<Image>().color = open ? Palette.Cream : Palette.Oat;
			_next += high + 8f;
			Icon(app, row.transform, 10, 10);
			Kit.Text(row.transform, app.ToString(), 90, 0, Rail - 28 - 90 - 56, high, 27, Palette.Ink, TextAnchor.MiddleLeft, open, false);
			Badge(row.transform, badge, Rail - 28 - 52, 25);
		}

		public override void AddPutAway(Action press) =>
			Kit.Button(Screen, "Put away", 24, Screen.sizeDelta.y - 88, Rail - 48, 64, UiKit.Look.Primary, press, 25);
	}

	/// <summary>The phone of everybody else: standing and narrow, with the apps in a dock at the bottom.</summary>
	public sealed class Phone : Handheld
	{
		const float Width = 540f, Height = 1040f, Bezel = 15f, Status = 46f, Dock = 124f, Layout = 600f;

		float _next = 20f;

		public override Vector2 Page => new Vector2(Bezel, Bezel + Status);
		public override float PageScale => (Width - Bezel * 2) / Layout;
		public override Vector2 PageSize => new Vector2(Layout, (Height - Bezel * 2 - Status - Dock) / PageScale);

		public Phone(UiKit kit, Transform parent) : base(kit)
		{
			Body = Shell(kit, "Phone", parent, Width, Height, 3.4f, 4f);
			Screen = kit.Card("Screen", Body, Bezel, Bezel, Width - Bezel * 2, Height - Bezel * 2, Palette.Oat, 2.6f);
			Dot("Camera", Screen, Screen.sizeDelta.x / 2f - 10f, 13f, 20f, Palette.Ink);
			Clock = kit.Text(Screen, "", 34, 0, 140, Status, 23, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			StatusIcons(Screen.sizeDelta.x - 32f, 14f);
			Still(kit.Card("Home", Screen, Screen.sizeDelta.x / 2f - 80f, Screen.sizeDelta.y - 14f, 160f, 6f, Palette.Ink, 0.2f));
		}

		public override void AddApp(GameScreens.Place app, bool open, string badge, Action press)
		{
			var place = Add(app, app.ToString(), open, press, _next);
			place.name = "App " + app;
			Badge(place.transform, badge, 82, 2);
			_next += 134f;
		}

		public override void AddPutAway(Action press) => Add(GameScreens.Place.None, "Put away", false, press, Screen.sizeDelta.x - 146f).name = "Put away";

		Button Add(GameScreens.Place app, string name, bool open, Action press, float x)
		{
			var button = Kit.Button(Screen, "", x, Screen.sizeDelta.y - Dock + 6f, 126, 98, UiKit.Look.Quiet, press, 20);
			button.GetComponent<Image>().color = open ? Palette.Cream : Palette.Oat;
			Icon(app, button.transform, 31, 4);
			Kit.Text(button.transform, name, 2, 68, 122, 28, 19, Palette.Ink, TextAnchor.MiddleCenter, open, false);
			return button;
		}
	}
}
