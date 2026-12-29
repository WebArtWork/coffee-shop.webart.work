using System;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class CalendarTests
	{
		[Test]
		public void ANewBusiness_BeginsToday()
		{
			var state = new BusinessState();
			Business.BeginOn(state, Business.FirstDateOf(state, new DateTime(2026, 12, 30, 15, 0, 0)));
			var business = new Business(state);
			Assert.AreEqual("30/12/2026", business.Written(1));
			Assert.AreEqual("31/12/2026", business.Written(2));
			Assert.AreEqual("01/01/2027", business.Written(3));
			Assert.AreEqual(2, business.WeekdayOf(1), "A Wednesday");
			Assert.AreEqual("New Year", business.OutsideOn(3).Holiday.Name);
		}

		[Test]
		public void AnOldSave_IsAtTodayAndPaysNothingTwice()
		{
			var state = new BusinessState { Tick = 270 * Business.DayTicks + 58, BilledMonth = 8 };
			var first = Business.FirstDateOf(state, new DateTime(2026, 12, 30));
			Business.BeginOn(state, first);
			var business = new Business(state);
			Assert.AreEqual("30/12/2026", business.Written(business.Day));
			var billed = state.BilledMonth;
			Business.BeginOn(state, Business.FirstDateOf(state, new DateTime(2027, 5, 1)));
			Assert.AreEqual(first, state.StartDate, "The date is given once");
			Assert.AreEqual(billed, state.BilledMonth);
		}

		[Test]
		public void Easter_MovesWithTheYear()
		{
			var business = new Business(new BusinessState { StartDate = Business.NumberOf(new DateTime(2026, 1, 1)) });
			long Day(int year, int month, int day) => (long)(new DateTime(year, month, day) - new DateTime(2026, 1, 1)).TotalDays + 1;
			foreach (var day in new[] { Day(2026, 4, 12), Day(2027, 5, 2), Day(2028, 4, 16) }) Assert.AreEqual("Easter", business.OutsideOn(day).Holiday?.Name, business.Written(day));
		}
	}
}
