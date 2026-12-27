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
		/// <summary>All of it: cash, the drawer, card money on its way and goods.</summary>
		public double WorthBefore;
		public double WorthAfter;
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
			var worth = business.Worth;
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
				WorthBefore = worth,
				WorthAfter = business.Worth,
				RatingBefore = rating,
				RatingAfter = state.Rating,
				ClosedReason = state.ClosedReason,
				GoodReviews = state.Reviews.Good - good,
				BadReviews = state.Reviews.Bad - bad,
			};
		}
	}
}
