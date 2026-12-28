using System;
using System.Collections.Generic;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The goods of the shop: how long each lasts, what is on its way, and the rule it is ordered by.</summary>
	public sealed class StockPanel
	{
		const float RowHeight = 40f;

		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		string _chosen = GoodsIds.Milk;

		Business Business => _game.Business;

		public StockPanel(UiKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var live = new List<Action>();
			foreach (var goods in Catalog.Ingredients)
			{
				live.Add(Row(panel, goods, x, y, width, rebuild));
				y += RowHeight;
			}
			live.Add(Rule(panel, Catalog.Ingredients[Catalog.GoodsAt(_chosen)], x, y + 8f, width));
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		Action Row(RectTransform panel, Ingredient goods, float x, float y, float width, Action rebuild)
		{
			var id = goods.Id;
			var row = _kit.Button(panel, "", x, y, width, RowHeight - 4f, UiKit.Look.Quiet, () =>
			{
				_chosen = id;
				rebuild();
			}, 20);
			row.name = "Goods " + id;
			row.GetComponent<Image>().color = _chosen == id ? Palette.Amber : Palette.Oat;
			var name = _kit.Text(row.transform, goods.Name, 14, 2, 186, 32, 22, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			const float barWidth = 130f;
			_kit.Card("Back", row.transform, 206, 12, barWidth, 12, Palette.Line, 0.25f);
			var bar = _kit.Card("Bar", row.transform, 206, 12, barWidth, 12, Palette.Good, 0.25f);
			var left = _kit.Text(row.transform, "", 346, 2, 100, 32, 20, Palette.Ink, TextAnchor.MiddleRight, false, false);
			var days = _kit.Text(row.transform, "", 452, 2, 116, 32, 20, Palette.Ink, TextAnchor.MiddleRight, true, false);
			var next = _kit.Text(row.transform, "", 574, 2, 150, 32, 18, Palette.Muted, TextAnchor.MiddleRight, false, false);
			return () =>
			{
				var amount = Business.Left(id);
				var used = Business.UsedPerDay(id);
				var lasts = used > 0 ? amount / used : 0;
				var danger = amount == 0 && used > 0 || Business.RunsOutToday(id);
				bar.sizeDelta = new Vector2(Mathf.Max(4f, barWidth * Mathf.Clamp01((float)(used > 0 ? lasts / Business.RuleOf(id).Days : amount > 0 ? 1 : 0))), 12f);
				bar.GetComponent<Image>().color = danger ? Palette.Danger : Palette.Good;
				name.color = danger ? Palette.Danger : Palette.Ink;
				days.color = danger ? Palette.Danger : Palette.Ink;
				UiBuilder.SetText(left, GoodsTexts.Amount(goods, amount));
				UiBuilder.SetText(days, used <= 0 ? "-" : danger ? Say.It("Runs out") : lasts >= 30 ? Say.It("30+ days") : Say.It("{0} days", lasts.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)));
				var delivery = Business.NextDelivery(id);
				UiBuilder.SetText(next, delivery == null ? "" : "+" + GoodsTexts.Amount(goods, Business.Ordered(id)) + ", " + When(delivery.At));
			};
		}

		string When(long at)
		{
			var days = at / Business.DayTicks + 1 - Business.Day;
			return days <= 0 ? Say.It("today") : days == 1 ? Say.It("tomorrow") : Say.It("in {0} d", days);
		}

		Action Rule(RectTransform panel, Ingredient goods, float x, float y, float width)
		{
			var id = goods.Id;
			var card = _kit.Card("Rule", panel, x, y, width, 200, Palette.Oat);
			_kit.Text(card, Say.It(goods.Name) + ", " + Say.It("{0} for 1 {1}", UiKit.Money(goods.Price), Say.It(goods.Unit)), 20, 6, 440, 38, 24, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var auto = _kit.Button(card, "", width - 246, 8, 230, 40, UiKit.Look.Primary, () => _game.OrderAutomatically(id), 20);
			auto.name = "Order automatically";

			Text Stepper(string text, string name, float top, Func<OrderRule, int> value, Action<OrderRule, int> change)
			{
				_kit.Text(card, text, 20, top, 270, 40, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				void Step(int by)
				{
					var rule = Business.RuleOf(id);
					change(rule, by);
					_game.SetOrderRule(id, rule.Level, rule.Days);
				}
				_kit.Button(card, "-", 296, top, 44, 40, UiKit.Look.Quiet, () => Step(-1), 26).name = name + " less";
				_kit.Button(card, "+", 410, top, 44, 40, UiKit.Look.Quiet, () => Step(1), 26).name = name + " more";
				return _kit.Text(card, Say.It("{0} d", value(Business.RuleOf(id))), 342, top, 66, 40, 22, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			}
			Stepper("Order when less is left than", "Level", 52, r => r.Level, (r, by) =>
			{
				r.Level = Math.Max(1, r.Level + by);
				r.Days = Math.Max(r.Days, r.Level);
			});
			Stepper("Order enough for", "Days", 98, r => r.Days, (r, by) =>
			{
				r.Days = Math.Max(1, r.Days + by);
				r.Level = Math.Min(r.Level, r.Days);
			});
			var courier = _kit.Button(card, "", width - 246, 56, 230, 78, UiKit.Look.Accent, () => _game.OrderNow(id), 20);
			courier.name = "Order now";

			var suppliers = new List<(Button Button, string Id)>();
			_kit.Text(card, "Supplier", 20, 148, 120, 40, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			var at = 146f;
			foreach (var supplier in Catalog.Suppliers)
			{
				if (supplier.Days == 0) continue;
				var button = _kit.Button(card, supplier.Name, at, 146, 284, 44, UiKit.Look.Quiet, () => _game.ChooseSupplier(supplier.Id), 19);
				button.name = "Supplier " + supplier.Id;
				suppliers.Add((button, supplier.Id));
				at += 290f;
			}
			return () =>
			{
				var own = Business.State.OrderRules.ContainsKey(id);
				UiKit.SetState(auto, own, own ? UiKit.Look.Primary : UiKit.Look.Quiet, own ? "Order by itself again" : "Ordered by itself");
				var problem = Business.WhyNotOrderNow(id);
				UiKit.SetState(courier, problem == null, UiKit.Look.Accent, problem != null && problem != "Not enough money" ? Say.It(problem) : Say.It("Courier in an hour") + "\n" + GoodsTexts.Amount(goods, Business.ExpressAmount(id)) + ", " + UiKit.Money(Business.ExpressPrice(id)));
				var manager = Business.Count(RoleIds.Purchasing) > 0;
				foreach (var (button, supplier) in suppliers)
				{
					var chosen = supplier == (manager ? SupplierIds.Maker : Business.State.SupplierId);
					UiKit.SetState(button, !manager, chosen ? UiKit.Look.Primary : UiKit.Look.Quiet, Catalog.Supplier(supplier).Name);
				}
			};
		}

		/// <summary>The line under the title of the panel.</summary>
		public string About()
		{
			var days = Business.State.Days;
			var chosen = Catalog.Supplier(Business.Count(RoleIds.Purchasing) > 0 ? SupplierIds.Maker : Business.State.SupplierId);
			return Say.It("Goods for {0}. Thrown away yesterday: {1}.", UiKit.Money(Business.StockValue), UiKit.Money(days.Count > 0 ? days[days.Count - 1].Waste : 0)) + " " + Say.It(chosen.About);
		}
	}
}
