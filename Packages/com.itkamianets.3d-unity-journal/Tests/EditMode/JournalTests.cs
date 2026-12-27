using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace ITKamianets.Engine.Journal.Tests
{
	public sealed class JournalTests
	{
		sealed class Software : IActivitySink
		{
			public readonly List<long> Got = new List<long>();
			public Action<long> Answer;
			public bool Broken;
			public void Send(IReadOnlyList<Activity> activities, Action<long> arrived)
			{
				if (Broken) throw new InvalidOperationException("no connection");
				Got.AddRange(activities.Select(a => a.Id));
				Answer = arrived;
			}
		}

		static ActivityBook Book(int count, bool negative = true)
		{
			var book = new ActivityBook();
			for (var i = 0; i < count; i++) book.Add(new Activity { App = "till", Kind = "unpaid", Negative = negative, Money = -10 });
			return book;
		}

		[Test]
		public void Book_KeepsTheLatestAndCountsAll()
		{
			var book = Book(ActivityBook.Kept + 20);
			Assert.AreEqual(ActivityBook.Kept, book.Latest.Count);
			Assert.AreEqual(21, book.Latest[0].Id);
			Assert.AreEqual(ActivityBook.Kept + 20, book.Failures["unpaid"].Count);
			Assert.AreEqual(-10 * (ActivityBook.Kept + 20), book.Failures["unpaid"].Money);
			Assert.IsNull(book.Find(1));
			Assert.IsNotNull(book.Find(21));
		}

		[Test]
		public void OnlyFailures_AskForAttention()
		{
			var book = Book(3);
			book.Add(new Activity { Kind = "sales", Money = 500 });
			Assert.AreEqual(3, book.UnseenFailures);
			Assert.IsFalse(book.Failures.ContainsKey("sales"));
			book.MarkSeen();
			Assert.AreEqual(0, book.UnseenFailures);
		}

		[Test]
		public void Outbox_SendsEachActivityUntilItArrived()
		{
			var book = Book(3);
			var software = new Software();
			var outbox = new Outbox(book, software);
			Assert.IsTrue(outbox.Send());
			Assert.IsFalse(outbox.Send(), "one parcel at a time");
			software.Answer(2);
			Assert.AreEqual(2, book.SentId);
			Assert.IsTrue(outbox.Send());
			CollectionAssert.AreEqual(new long[] { 1, 2, 3, 3 }, software.Got);
			software.Answer(0);
			Assert.AreEqual(2, book.SentId, "it did not arrive");
			outbox.Send();
			software.Answer(99);
			Assert.AreEqual(3, book.SentId);
			Assert.IsFalse(outbox.Send(), "nothing new");
		}

		[Test]
		public void Outbox_SurvivesABrokenConnection()
		{
			var book = Book(1);
			var software = new Software { Broken = true };
			var outbox = new Outbox(book, software);
			Assert.Throws<InvalidOperationException>(() => outbox.Send());
			Assert.IsFalse(outbox.Busy);
			software.Broken = false;
			Assert.IsTrue(outbox.Send());
		}

		[Test]
		public void Outbox_TellsWhatWasMissed() => Assert.AreEqual(5, new Outbox(Book(ActivityBook.Kept + 5), new Software()).Missed);
	}
}
