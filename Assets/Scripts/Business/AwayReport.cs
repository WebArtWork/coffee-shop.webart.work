using System;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What happened in the business while the game was shut.</summary>
	public sealed class AwayReport
	{
		public TimeSpan Away;
		public long Days;
		public Ledger Result;
		public double CashBefore;
		public double CashAfter;
		/// <summary>What the goods in the shop had cost.</summary>
		public double StockBefore;
		public double StockAfter;
		public double RatingBefore;
		public double RatingAfter;
		public string ClosedReason;
		public int GoodReviews;
		public int BadReviews;

		/// <summary>Calculates the business up to <paramref name="nowMs"/> and tells what changed. Null when no time counted (closed shop, clock turned back).</summary>
		public static AwayReport Calculate(Business business, long nowMs)
		{
			var state = business.State;
			var before = state.Total.Copy();
			var cash = state.Cash;
			var stock = business.StockValue;
			var rating = state.Rating;
			var tick = state.Tick;
			var (good, bad) = (state.Reviews.Good, state.Reviews.Bad);
			var passed = business.AdvanceTo(nowMs);
			if (passed <= 0) return null;
			return new AwayReport
			{
				Away = TimeSpan.FromMilliseconds(passed),
				Days = state.Tick / Business.DayTicks - tick / Business.DayTicks,
				Result = state.Total.Since(before),
				CashBefore = cash,
				CashAfter = state.Cash,
				StockBefore = stock,
				StockAfter = business.StockValue,
				RatingBefore = rating,
				RatingAfter = state.Rating,
				ClosedReason = state.ClosedReason,
				GoodReviews = state.Reviews.Good - good,
				BadReviews = state.Reviews.Bad - bad,
			};
		}
	}
}
