using System.Collections.Generic;
using ITKamianets.Engine.Journal;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The words for what the programs record. English is the key of the translation.</summary>
	public static class JournalTexts
	{
		static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
		{
			[ActivityIds.Unpaid] = "Left without paying",
			[ActivityIds.Refund] = "Money back for a bad drink",
			[ActivityIds.ShortChange] = "Too much change given",
			[ActivityIds.TillTheft] = "Money stolen from the till",
			[ActivityIds.FakeMoney] = "Fake banknote in the till",
			[ActivityIds.Chargeback] = "The bank took a payment back",
			[ActivityIds.DessertTheft] = "Desserts stolen: {0}",
			[ActivityIds.Spoiled] = "Milk spoiled, litres: {0}",
			[ActivityIds.ShortDelivery] = "Supplier brought too little",
			[ActivityIds.Broken] = "Cups broken: {0}",
			[ActivityIds.Late] = "Came late to work",
			[ActivityIds.NotCollected] = "Online order not picked up",
			[ActivityIds.CardAbuse] = "Free coffee taken twice",
			[ActivityIds.DaySales] = "Sales of the day: {0}",
			[ActivityIds.DaySupplies] = "Ingredients of the day",
			[ActivityIds.DayTaxes] = "Taxes of the day",
			[ActivityIds.DayWages] = "Wages of the day",
			[ActivityIds.Returned] = "Money came back",
		};

		public static string Title(Activity activity) => Titles.TryGetValue(activity.Kind, out var text) ? Say.It(text, UiKit.Whole(activity.Count)) : activity.Kind;

		public static IEnumerable<string> All() => Titles.Values;
		public static bool Knows(string kind) => Titles.ContainsKey(kind);
	}
}
