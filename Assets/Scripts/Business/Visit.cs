using System;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	public enum VisitState { Waiting, Served, Left, SoldOut }

	/// <summary>The player as a guest of the own shop: what they ordered and how it went.</summary>
	public sealed class Visit
	{
		public long Number;
		public Drink Drink;
		public VisitState State;
		public long Since;
		public int Patience;
		/// <summary>Minutes in the queue.</summary>
		public int Waited;
		public double Price;
		/// <summary>0 to 1: the drink, the tables and the floor, the room.</summary>
		public double Coffee, Clean, Comfort;
		/// <summary>What an honest guest would write, 1 to 5.</summary>
		public int Stars;
		/// <summary>One of <see cref="ReasonIds"/>: what the guest remembers most.</summary>
		public string Reason;
	}

	/// <summary>
	/// A visit of the player. The player takes the place of the next guest who would come, so the shop earns neither more nor less
	/// by it. The team serves for real; only the review stays on the phone and never changes the rating. Not saved, like a shift.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>Null when the player is no guest now.</summary>
		public Visit Visit { get; private set; }
		/// <summary>The line of the menu the guest who orders now has chosen already; -1 for everybody else.</summary>
		int _wanted = -1;

		/// <summary>Guests can come in at this minute.</summary>
		public bool DoorsAreOpen => State.Open && !IsNight && !Moving && SupplyNow != Supply.Closed;

		public bool QueueIsFull => State.Queue >= QueueLimit;

		/// <summary>In front of the player; -1 when they do not wait.</summary>
		public int BeforeVisitor => Visit == null ? -1 : State.Line.FindIndex(w => w.Number == Visit.Number);

		string WhyNotVisit(string roleId) =>
			CurrentInterior == null ? "Choose an interior first" : roleId == RoleIds.Client && !State.Open ? "Open the shop first" : null;

		/// <summary>The player joins the queue. False when the doors are closed or the queue is too long.</summary>
		public bool StartVisit(string drinkId)
		{
			EndVisit();
			var drink = Array.Find(AllDrinks, d => d.Id == drinkId);
			var s = State;
			if (drink == null || !DoorsAreOpen || QueueIsFull) return false;
			s.Today.Arrived++;
			s.Total.Arrived++;
			s.HourArrived++;
			s.ArrivalPart -= 1;
			Join(s.Total.Arrived);
			var waiter = s.Line[s.Line.Count - 1];
			Visit = new Visit { Number = waiter.Number, Drink = drink, Since = waiter.Since, Patience = waiter.Patience };
			return true;
		}

		/// <summary>Whoever still waits becomes a guest like the others.</summary>
		public void EndVisit() => Visit = null;

		bool IsVisitor(Waiter waiter) => Visit != null && Visit.State == VisitState.Waiting && waiter.Number == Visit.Number;

		void VisitEnds(VisitState how)
		{
			Visit.State = how;
			Visit.Waited = (int)(State.Tick - Visit.Since);
			Visit.Stars = how == VisitState.SoldOut ? 2 : 1;
			Visit.Reason = how == VisitState.SoldOut ? ReasonIds.SoldOut : ReasonIds.Wait;
			_wanted = -1;
		}

		void ServeVisitor(Order order, Waiter waiter, IBusinessListener listener)
		{
			OneOf(RoleIds.Cashier, State.CustomerNumber, out var person, out _);
			var sale = Complete(order, false, person);
			sale.Visitor = true;
			VisitEnds(VisitState.Served);
			Visit.Price = order.Amount;
			(Visit.Coffee, Visit.Clean, Visit.Comfort) = (CoffeeOfTeam, State.Cleanliness, CurrentInterior?.Comfort ?? 0);
			_seen.Clear();
			See(ReasonIds.Quick, ReasonIds.Wait, 1 - waiter.Annoyed(State.Tick), 0.35);
			See(ReasonIds.GoodCoffee, ReasonIds.BadCoffee, Visit.Coffee, 0.30);
			See(ReasonIds.Clean, ReasonIds.Dirty, Visit.Clean, 0.20);
			See(ReasonIds.Cozy, ReasonIds.Plain, Visit.Comfort, 0.15);
			// As kind as the average guest of Tell, without the luck.
			Visit.Stars = Opinion.Stars(_seen, 0.35);
			var about = _seen[Opinion.About(_seen, Visit.Stars)];
			Visit.Reason = Visit.Stars >= 4 ? about.Praise : about.Complaint;
			_seen.Clear();
			listener?.CustomerServed(sale);
		}
	}
}
