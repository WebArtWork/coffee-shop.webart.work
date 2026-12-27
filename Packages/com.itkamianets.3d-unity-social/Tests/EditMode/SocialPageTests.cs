using NUnit.Framework;

namespace ITKamianets.Engine.Social.Tests
{
	public sealed class SocialPageTests
	{
		[Test]
		public void GoodPosts_ReachMorePeopleAndBringMoreFollowers()
		{
			var good = new SocialPage();
			var bad = new SocialPage();
			var first = good.Publish(new SocialPost { Quality = 1 }, 0.5);
			var second = bad.Publish(new SocialPost { Quality = 0.2 }, 0.5);
			Assert.Greater(first.Reach, second.Reach);
			Assert.Greater(good.Followers, bad.Followers);
		}

		[Test]
		public void Likes_GrowAndNeverFall()
		{
			var post = new SocialPage().Publish(new SocialPost { Tick = 100, Quality = 1 }, 1);
			Assert.AreEqual(0, SocialPage.Likes(post, 100, 750));
			var last = 0;
			for (var now = 100; now < 6000; now += 50)
			{
				var likes = SocialPage.Likes(post, now, 750);
				Assert.GreaterOrEqual(likes, last);
				last = likes;
			}
			Assert.GreaterOrEqual(last, post.Reach - 1);
		}

		[Test]
		public void OldPosts_AreForgottenButCounted()
		{
			var page = new SocialPage();
			for (var i = 0; i < 100; i++) page.Publish(new SocialPost { Tick = i, Quality = 0.5 }, 0.5);
			Assert.AreEqual(SocialPage.Kept, page.Posts.Count);
			Assert.AreEqual(100, page.Published);
			Assert.AreEqual(100, page.Posts[page.Posts.Count - 1].Id);
		}
	}
}
