using System;
using System.Globalization;

namespace WebArtWork.CoffeeShop
{
	/// <summary>How amounts of goods are written: "3.5 kg", "120 pcs".</summary>
	public static class GoodsTexts
	{
		/// <summary>The name of a line on a receipt.</summary>
		public static string Item(string id)
		{
			foreach (var drink in Catalog.Drinks)
				if (drink.Id == id) return Say.It(drink.Name);
			return Say.It(id == Business.SandwichLine ? "Sandwich" : "Dessert");
		}

		public static string Amount(string id, double amount) => Amount(Catalog.Ingredients[Catalog.GoodsAt(id)], amount);

		public static string Amount(Ingredient goods, double amount)
		{
			var units = amount / goods.PerUnit;
			return Math.Round(units, units < 10 ? 1 : 0).ToString("0.#", CultureInfo.InvariantCulture) + " " + Say.It(goods.Unit);
		}
	}
}
