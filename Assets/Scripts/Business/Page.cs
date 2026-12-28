using System;
using System.Collections.Generic;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;

namespace WebArtWork.CoffeeShop
{
	/// <summary>A post before it is published. The player makes the photo and chooses the text.</summary>
	public sealed class PostDraft
	{
		/// <summary>The name of the <see cref="Spot"/> in the photo.</summary>
		public string Subject;
		/// <summary>English, the key of the translation.</summary>
		public string Text;
		public float[] View;
	}

	/// <summary>The social page of the shop: posts of the player and of the marketing specialist, and the people who follow it.</summary>
	public sealed partial class Business
	{
		/// <summary>The marketing specialist posts once a day, at 10:00.</summary>
		const int PostTick = 2 * HourTicks;
		static readonly string[] Subjects = { "Machine", "Display", "Sign", "Table" };

		/// <summary>What the player made in this task of the marketing role.</summary>
		public PostDraft Draft { get; set; }

		/// <summary>People who follow the page come more often: up to 12% more guests.</summary>
		public double FollowersFactor => 1 + 0.12 * State.Page.Followers / (State.Page.Followers + 1500);

		public int Likes(SocialPost post) => SocialPage.Likes(post, State.Tick, DayTicks);
		public int Comments(SocialPost post) => SocialPage.Comments(post, State.Tick, DayTicks);

		SocialPost Publish(PostDraft draft, double quality, string authorId, string authorName, IBusinessListener listener)
		{
			var page = State.Page;
			var post = page.Publish(new SocialPost
			{
				Tick = State.Tick, Text = draft.Text, Subject = draft.Subject, Place = State.InteriorId, View = draft.View,
				AuthorId = authorId, AuthorName = authorName, Quality = quality,
			}, Chance.Of(page.LastId, 61));
			_ratesReady = false;
			listener?.Posted(post);
			return post;
		}

		void PostOfTheDay(IBusinessListener listener)
		{
			foreach (var employee in State.Team)
			{
				// Posts for the days off are prepared before; only an ill specialist posts nothing.
				if (employee.RoleId != RoleIds.Marketing || employee.Week == 0 || !CanWork(employee, Day)) continue;
				// Somebody on a pause posts nothing today. The player in this role makes the posts by hand.
				if (IsIdle(employee) || ShiftRole == RoleIds.Marketing) return;
				var number = State.Page.LastId;
				var subject = Subjects[(int)(Chance.Of(number, 67) * Subjects.Length)];
				var text = SocialTexts.Posts[(int)(Chance.Of(number, 71) * SocialTexts.Posts.Count)].Right;
				Publish(new PostDraft { Subject = subject, Text = text }, 0.35 + Clamp((employee.Skill - 0.8) / 0.45, 0, 1) * 0.5, employee.Id, employee.Name, listener);
				return;
			}
		}

		/// <summary>The owner tells the news: the shop opens, or looks different.</summary>
		void News(string text, string subject) => Publish(new PostDraft { Subject = subject, Text = text }, 0.6, OwnerId, null, null);
	}
}
