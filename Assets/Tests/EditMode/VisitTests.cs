using System.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The player as a guest of the own shop.</summary>
	public sealed class VisitTests
	{
		static Business NewShop(params string[] team)
		{
			var business = new Business(new BusinessState { Cash = 1_000_000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			foreach (var role in team) Crew.Hire(business, role);
			business.OpenShop();
			for (var i = 0; i < 120; i++) business.Advance(1);
			return business;
		}

		[Test]
		public void Visit_IsServedByTheTeam()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			var arrived = business.State.ArrivalPart;
			Assert.IsTrue(business.StartVisit("latte"));
			Assert.AreEqual(arrived - 1, business.State.ArrivalPart, 1e-9, "The player takes the place of the next guest");
			Assert.AreEqual(business.State.Queue - 1, business.BeforeVisitor);
			var reviews = business.State.Reviews.LastId;
			for (var i = 0; i < 100 && business.Visit.State == VisitState.Waiting; i++) business.Advance(1);
			var visit = business.Visit;
			Assert.AreEqual(VisitState.Served, visit.State);
			Assert.AreEqual(business.OnMenu("latte").Price, visit.Price, 0.01);
			Assert.That(visit.Stars, Is.InRange(1, 5));
			Assert.IsNotNull(visit.Reason);
			Assert.AreEqual(-1, business.BeforeVisitor);
			Assert.AreEqual(business.State.Queue, business.State.Line.Count);
		}

		[Test]
		public void Visit_EndsWhenTheDrinkIsSoldOutOrTheDoorsClose()
		{
			var business = NewShop();
			// The owner alone has a long queue.
			while (!business.StartVisit("latte")) business.Advance(1);
			// Nobody is quick enough on this evening.
			while (!business.IsNight && business.Visit.State == VisitState.Waiting) business.Advance(1);
			Assert.AreNotEqual(VisitState.Waiting, business.Visit.State);
			while (!business.IsNight) business.Advance(1);
			Assert.IsFalse(business.StartVisit("latte"), "At night the doors are closed");
			Assert.IsNull(business.Visit);
		}

		[Test]
		public void Visitors_AreNoShift()
		{
			var business = NewShop(RoleIds.Barista);
			foreach (var role in Catalog.Visitors)
			{
				Assert.IsNull(business.StartShift(role.Id));
				Assert.IsNull(business.ShiftRole);
				Assert.IsFalse(business.PlayerIsIdle);
			}
			business.CloseShop();
			Assert.IsNull(business.WhyNotWork(RoleIds.Owner), "The owner has the key");
			Assert.IsNotNull(business.WhyNotWork(RoleIds.Client));
		}

		[Test]
		public void Client_GoesThroughTheWholeVisit()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			var job = (ClientJob)Jobs.Create(RoleIds.Client, business, 5);
			job.Update(0.1);
			Assert.IsTrue(job.Steps.All(step => !string.IsNullOrEmpty(step.Tip)));
			job.Press(Spot.Sign);
			job.Answer(0);
			job.Press(Spot.Queue);
			for (var i = 0; i < 100 && job.At == 2; i++)
			{
				business.Advance(1);
				job.Update(1);
			}
			job.Press(Spot.Pickup);
			job.Press(Spot.Table);
			for (var i = 0; i < 40 && job.Done == 0; i++) job.Update(1);
			Assert.AreEqual(1, job.Done);
			Assert.IsNotNull(job.LastVisit);
			Assert.IsNull(business.Visit);
		}
	}
}
