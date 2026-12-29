using System;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The owner walks through the shop. There is nothing to do by hand: the tablet says how the business is.</summary>
	public sealed class OwnerJob : RoleJob
	{
		long _tick = -1;

		public OwnerJob(Business business, int seed) : base(business, seed) { }

		protected override bool WasShown => true;

		protected override void Plan()
		{
			if (_tick == Business.State.Tick && Waiting != "") return;
			_tick = Business.State.Tick;
			Waiting = Say.It(Panels.Advice(Business));
		}
	}

	/// <summary>The player as a guest: chooses from the menu, waits like everybody, drinks and says what it was like.</summary>
	public sealed class ClientJob : RoleJob
	{
		readonly List<Drink> _menu = new List<Drink>();
		JobStep _join;
		string _drink;
		bool _over;

		public ClientJob(Business business, int seed) : base(business, seed)
		{
			StepDone += step =>
			{
				if (step != _join) return;
				if (Business.StartVisit(_drink)) Joined?.Invoke();
				else _over = true;
			};
		}

		/// <summary>The player stands in the queue now.</summary>
		public event Action Joined;
		/// <summary>Whether the drink stands on the counter already; without a scene it always does.</summary>
		public Func<bool> IsHanded;
		public Visit LastVisit { get; private set; }
		/// <summary>A visit is over, a good or a bad one.</summary>
		public event Action<Visit> Over;

		protected override bool WasShown => true;
		protected override bool Lost => _over;

		public override void Update(double seconds)
		{
			var visit = Business.Visit;
			if (visit != null && (visit.State == VisitState.Left || visit.State == VisitState.SoldOut)) End(visit);
			base.Update(seconds);
		}

		void End(Visit visit)
		{
			LastVisit = visit;
			_over = true;
			Business.EndVisit();
			Over?.Invoke(visit);
		}

		protected override void Plan()
		{
			_over = false;
			if (!Business.DoorsAreOpen)
			{
				Waiting = Say.It(Business.IsNight ? "Night. The first guests come at 08:00." : "The doors are closed now. Guests have to wait outside.");
				return;
			}
			if (Business.QueueIsFull)
			{
				Waiting = Say.It("The queue is too long. Other guests turn around at the door now, and so do you.");
				return;
			}
			Note = Say.It("You are a guest today");
			_menu.Clear();
			_menu.AddRange(Catalog.Drinks.Where(d => Business.OnMenu(d.Id).On));
			Choose(Spot.Sign, Say.It("Choose from the menu"), Say.It("Menu"), Say.It("Scan the QR code and choose what you would like."), _menu.Select(d => Say.It("{0}, {1}", Say.It(d.Name), UiKit.Money(Business.OnMenu(d.Id).Price))).ToArray()).Tip = Say.It("This is the real menu with the prices of today.");
			_join = Add(StepKind.Do, Spot.Queue, Say.It("Stand in the queue"));
			_join.Tip = Say.It("At the end of the queue, like everybody else.");
			Watch(Spot.Queue, Say.It("Wait for your turn"), () => Business.Visit?.State == VisitState.Served && (IsHanded == null || IsHanded())).Tip = Say.It("Look around: this is what your guests see while they wait.");
			Add(StepKind.Do, Spot.Pickup, Say.It("Take your drink")).Tip = Say.It("It is ready at the counter.");
			Add(StepKind.Wait, Business.Location.Room > 0 ? Spot.Table : Spot.Pickup, Say.It("Drink it"), Timings.Drink, Item.Coffee, ShopSound.Click).Tip = Say.It("Find a table. Is it clean? Is it cosy?");
		}

		protected override void OnAnswer(int option, bool right) => _drink = _menu[option].Id;

		protected override bool Finish(double quality, Skill skill, bool shown)
		{
			var visit = Business.Visit;
			if (visit == null) return false;
			LastVisit = visit;
			Business.EndVisit();
			Report(new WorkResult { RoleId = RoleIds.Client, Quality = (visit.Stars - 1) / 4.0, Visit = visit });
			Over?.Invoke(visit);
			return true;
		}
	}
}
