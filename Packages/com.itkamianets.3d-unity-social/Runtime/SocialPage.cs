using System;
using System.Collections.Generic;

namespace ITKamianets.Engine.Social
{
	/// <summary>One post of the business. Plain data for the save.</summary>
	public sealed class SocialPost
	{
		public long Id;
		public long Tick;
		/// <summary>The key of the text; the game translates it when it draws.</summary>
		public string Text;
		/// <summary>What the photo shows, an id of the game.</summary>
		public string Subject;
		/// <summary>Where it was taken, an id of the game (an interior, a branch).</summary>
		public string Place;
		public string AuthorId;
		public string AuthorName;
		/// <summary>0 to 1: the photo and the text together.</summary>
		public double Quality;
		/// <summary>Likes it gets in the end.</summary>
		public int Reach;
		/// <summary>The camera of the photo (x, y, z, yaw, pitch, field of view), so the game can draw it again instead of saving pictures. Null: the game chooses.</summary>
		public float[] View;
	}

	/// <summary>The page of a business in a social network: its posts, its followers, and how both grow.</summary>
	public sealed class SocialPage
	{
		public const int Kept = 30;

		public long LastId;
		/// <summary>All posts since the start; only the latest are kept.</summary>
		public long Published;
		public double Followers = 40;
		/// <summary>Oldest first.</summary>
		public List<SocialPost> Posts = new List<SocialPost>();

		/// <summary>Adds a post. <paramref name="luck"/> is 0 to 1 and comes from the game, so it can be the same after time away.</summary>
		public SocialPost Publish(SocialPost post, double luck)
		{
			post.Id = ++LastId;
			Published++;
			post.Quality = Math.Max(0, Math.Min(1, post.Quality));
			post.Reach = (int)Math.Round((12 + Followers * 0.18) * (0.3 + post.Quality) * (0.85 + 0.3 * luck));
			Posts.Add(post);
			if (Posts.Count > Kept) Posts.RemoveAt(0);
			// The bigger the page, the harder it is to find somebody new.
			Followers += (2 + 18 * post.Quality * post.Quality) / (1 + Followers / 5000);
			return post;
		}

		/// <summary>People follow or stop following for another reason, for example a review.</summary>
		public void Follow(double change) => Followers = Math.Max(0, Followers + change);

		/// <summary>Likes now: quick at first, almost all after three days.</summary>
		public static int Likes(SocialPost post, long now, int dayTicks) => (int)(post.Reach * Grown(post, now, dayTicks));

		/// <summary>One person in twelve who like it also writes something.</summary>
		public static int Comments(SocialPost post, long now, int dayTicks) => Likes(post, now, dayTicks) / 12;

		static double Grown(SocialPost post, long now, int dayTicks) => 1 - Math.Exp(-1.6 * Math.Max(0, now - post.Tick) / dayTicks);
	}
}
