using System;
using System.Collections.Generic;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What is on the menu, for how much, what it costs and how it sells.</summary>
	public sealed class MenuPanel
	{
		const float RowHeight = 35f;
		const int Step = 5;

		readonly UiKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public MenuPanel(UiKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		/// <summary>The line under the title of the panel.</summary>
		public string About() => Say.It("{0} things, prices {1}% of the usual ones. 10 to 12 things are best.", Business.MenuLength, Math.Round(Business.PriceOfMenu * 100));

		public Action Fill(RectTransform panel, float x, float y, float width)
		{
			void Head(string text, float at, float wide) => _kit.Text(panel, text, x + at, y, wide, 26, 17, Palette.Muted, TextAnchor.MiddleRight, false, false);
			Head("Price", 336, 90);
			Head("Goods", 478, 70);
			Head("Stays", 552, 70);
			Head("Sold, 7 days", 626, 110);
			y += 26f;
			var live = new List<Action>();
			foreach (var line in Business.Menu)
			{
				live.Add(Row(panel, line, x, y, width));
				y += RowHeight;
			}
			y += 6f;
			var third = (width - 12f) / 3f;
			for (var i = 0; i < Catalog.PriceNames.Length; i++)
			{
				var level = i;
				_kit.Button(panel, new[] { "All cheap", "All normal", "All expensive" }[i], x + i * (third + 6f), y, third, 38, UiKit.Look.Quiet, () => _game.SetPriceLevel(level), 19).name = "Prices " + i;
			}
			y += 43f;
			var half = (width - 6f) / 2f;
			var state = Business.State;
			_kit.Button(panel, "Drink and dessert: 10% less for it", x, y, half, 38, state.Combo ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetCombo(!state.Combo), 18).name = "Combo";
			_kit.Button(panel, "Happy hours 14 to 16: 20% less", x + half + 6f, y, half, 38, state.HappyHour ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetHappyHour(!state.HappyHour), 18).name = "Happy hour";
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		Action Row(RectTransform panel, MenuLine line, float x, float y, float width)
		{
			var usual = Business.UsualPrice(line.Id);
			var cost = Business.CostOf(line.Id);
			var on = _kit.Button(panel, line.On ? "On" : "Off", x, y, 54, RowHeight - 4f, line.On ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetOnMenu(line.Id, !line.On), 17);
			on.name = "Menu " + line.Id;
			_kit.Text(panel, GoodsTexts.Item(line.Id), x + 64, y, 180, RowHeight - 4f, 20, line.On ? Palette.Ink : Palette.Muted, TextAnchor.MiddleLeft, line.On, false);
			var note = _kit.Text(panel, "", x + 244, y, 96, RowHeight - 4f, 15, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			void Change(int by) => _game.SetPrice(line.Id, line.Price + by);
			_kit.Button(panel, "-", x + 342, y, 32, RowHeight - 4f, UiKit.Look.Quiet, () => Change(-Step), 22).name = "Cheaper " + line.Id;
			_kit.Text(panel, UiKit.Money(line.Price), x + 374, y, 64, RowHeight - 4f, 20, line.Price > usual * 1.2 ? Palette.Danger : Palette.Ink, TextAnchor.MiddleCenter, true, false);
			_kit.Button(panel, "+", x + 438, y, 32, RowHeight - 4f, UiKit.Look.Quiet, () => Change(Step), 22).name = "Dearer " + line.Id;
			_kit.Text(panel, UiKit.Money(cost), x + 478, y, 70, RowHeight - 4f, 19, Palette.Muted, TextAnchor.MiddleRight, false, false);
			var stays = Math.Round((1 - cost / line.Price) * 100);
			_kit.Text(panel, stays + "%", x + 552, y, 70, RowHeight - 4f, 19, stays < 40 ? Palette.Danger : Palette.Good, TextAnchor.MiddleRight, true, false);
			var sold = _kit.Text(panel, "", x + 626, y, 110, RowHeight - 4f, 20, Palette.Ink, TextAnchor.MiddleRight, true, false);
			return () =>
			{
				UiBuilder.SetText(sold, UiKit.Whole(Business.SoldLately(line.Id)));
				UiBuilder.SetText(note, line.On && !line.Ready ? Say.It("goods come") : "");
			};
		}
	}
}
