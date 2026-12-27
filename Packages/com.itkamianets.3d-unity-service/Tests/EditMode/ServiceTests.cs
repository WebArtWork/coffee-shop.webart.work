using System.Collections.Generic;
using NUnit.Framework;

namespace ITKamianets.Engine.Service.Tests
{
	public sealed class ServiceTests
	{
		[Test]
		public void Waiters_LeaveWhenTheirPatienceEnds()
		{
			var line = new List<Waiter> { new Waiter { Since = 0, Patience = 50 }, new Waiter { Since = 0, Patience = 20 } };
			Assert.AreEqual(-1, WaitingLine.WhoLeaves(line, 19));
			Assert.AreEqual(1, WaitingLine.WhoLeaves(line, 20));
			Assert.AreEqual(0, WaitingLine.WhoLeaves(line, 50));
			Assert.AreEqual(1, WaitingLine.WhoLeaves(line, 50, 1));
			for (var i = 0; i < 500; i++) Assert.That(WaitingLine.Patience(i, 40, 70), Is.InRange(40, 70));
			Assert.AreEqual(WaitingLine.Patience(7, 40, 70), WaitingLine.Patience(7, 40, 70));
		}

		[Test]
		public void Attention_KnowsWhoDoesNothing()
		{
			var attention = new Attention(10);
			for (var i = 0; i < 10; i++) attention.Tick();
			Assert.IsFalse(attention.Idle);
			attention.Tick();
			Assert.IsTrue(attention.Idle);
			attention.Active();
			Assert.IsFalse(attention.Idle);
		}

		[Test]
		public void Pauses_FitIntoTheHourAndFollowTheChance()
		{
			var count = 0;
			for (var hour = 0; hour < 10000; hour++)
			{
				if (!Pauses.In(42, hour, 0.1, 60, 15, 30, out var from, out var to)) continue;
				count++;
				Assert.IsTrue(from >= 0 && to <= 60 && to - from >= 15 && to - from <= 30);
			}
			Assert.That(count, Is.InRange(850, 1150));
		}

		[Test]
		public void Reviews_CountForThePersonEvenWhenTheTextIsGone()
		{
			var book = new ReviewBook();
			for (var i = 0; i < 100; i++) book.Add(new Review { Stars = i % 2 == 0 ? 1 : 5, StaffId = "anna" });
			book.Add(new Review { Stars = 9 });
			Assert.AreEqual(ReviewBook.Kept, book.Latest.Count);
			Assert.AreEqual(100, book.ScoreOf("anna").Count);
			Assert.AreEqual(3, book.ScoreOf("anna").Average, 0.001);
			Assert.AreEqual(5, book.Latest[book.Latest.Count - 1].Stars);
			Assert.AreEqual(ReviewBook.Kept, book.Unseen);
			book.MarkSeen();
			Assert.AreEqual(0, book.Unseen);
			book.Forget("anna");
			Assert.AreEqual(0, book.ScoreOf("anna").Count);
		}

		[Test]
		public void Opinion_IsAboutTheWorstOrTheBest()
		{
			var seen = new List<Impression> { new Impression { Score = 0.1, Weight = 0.5 }, new Impression { Score = 1, Weight = 0.5 } };
			Assert.AreEqual(3, Opinion.Stars(seen));
			Assert.AreEqual(0, Opinion.About(seen, 2));
			Assert.AreEqual(1, Opinion.About(seen, 5));
		}
	}
}
