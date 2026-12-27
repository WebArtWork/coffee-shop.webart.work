using System;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using ITKamianets.Engine.Social.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The social page of the shop: fills the page of 3d-unity-social with the posts and the reviews of the business.</summary>
	public sealed class PagePanel : ISocialSkin
	{
		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		readonly SocialPageView _view;
		readonly PhotoBooth _booth;
		Business _drawn;

		Business Business => _game.Business;

		public PagePanel(UiKit kit, CoffeeShopGame game, PhotoBooth booth)
		{
			_kit = kit;
			_game = game;
			_booth = booth;
			_view = new SocialPageView(this, new SocialColours
			{
				Brand = Palette.Brand, OnBrand = Palette.Cream, Card = Palette.Oat, Ink = Palette.Ink, Muted = Palette.Muted,
				Good = Palette.Good, Bad = Palette.Danger, Star = Palette.Amber, NoStar = Palette.Disabled, Heart = Palette.Terracotta,
			});
			_view.Pressed = _game.AnswerReview;
			_view.FeedbackSeen = () => Business.State.Reviews.MarkSeen();
		}

		public void Show(bool feedback) => _view.Show(feedback);

		public Action Fill(RectTransform panel, Action rebuild)
		{
			// After starting over the numbers of the posts begin again.
			if (_drawn != null && _drawn != Business) _booth.Forget();
			_drawn = Business;
			var (posts, reviews) = (Business.State.Page.LastId, Business.State.Reviews.LastId);
			_view.Draw(panel, 32, 24, Panels.Width - 64, Panels.Height - 44, Content());
			return () =>
			{
				// Something new appears while the page is open.
				if (Business.State.Page.LastId != posts || Business.State.Reviews.LastId != reviews) rebuild();
			};
		}

		SocialContent Content()
		{
			var state = Business.State;
			var page = state.Page;
			var content = new SocialContent
			{
				Name = Say.It("Our coffee shop"),
				About = Say.It("Coffee, cakes and good company"),
				Badge = Say.It("CS"),
				Stats = new[]
				{
					(UiKit.Whole(page.Published), Say.It("posts")),
					(UiKit.Whole(page.Followers), Say.It("followers")),
					(state.Rating.ToString("0.0"), Say.It("rating")),
				},
				PostsTab = Say.It("Our posts"),
				FeedbackTab = state.Reviews.Unseen > 0 ? Say.It("Feedback ({0} new)", state.Reviews.Unseen) : Say.It("Feedback"),
				Back = Say.It("All posts"),
				NoPosts = Say.It("No posts yet. Work a shift in marketing, or hire a specialist who posts every day."),
				NoFeedback = Say.It("Nobody has written anything yet."),
			};
			for (var i = page.Posts.Count - 1; i >= 0; i--)
			{
				var post = page.Posts[i];
				var comments = Business.Comments(post);
				var card = new SocialPostCard
				{
					Id = post.Id, Photo = _booth.Photo(post), Text = Say.It(post.Text), When = Ago(post.Tick),
					Author = post.AuthorName == null ? Say.It("Posted by you") : Say.It("Posted by: {0}", Say.It(post.AuthorName)),
					Likes = UiKit.Whole(Business.Likes(post)), Comments = Say.It("Comments: {0}", comments),
					Replies = new string[Math.Min(2, comments)],
				};
				for (var r = 0; r < card.Replies.Length; r++)
					card.Replies[r] = Say.It(SocialTexts.Guest((int)(post.Id * 7 + r * 5))) + ": " + Say.It(SocialTexts.Comment(post.Quality, (int)post.Id + r));
				content.Posts.Add(card);
			}
			for (var i = state.Reviews.Latest.Count - 1; i >= 0; i--)
			{
				var review = state.Reviews.Latest[i];
				content.Feedback.Add(new SocialReviewCard
				{
					Id = review.Id, Stars = review.Stars, Guest = Say.It(SocialTexts.Guest(review.Variant)), When = Ago(review.Tick),
					Text = Say.It(SocialTexts.Of(review)), About = About(review),
					Action = review.Answered ? null : Say.It(review.Bad ? "Say sorry" : "Say thank you"),
					Done = review.Answered ? Say.It("You answered") : null,
				});
			}
			return content;
		}

		/// <summary>Who the review is about, for example "About: Olena, barista".</summary>
		public static string About(Review review)
		{
			if (review.StaffId == null) return Say.It("About the shop");
			var name = review.StaffId == Business.OwnerId ? Say.It("you") : Say.It(review.StaffName);
			var role = Catalog.Role(review.RoleId);
			return role == null ? Say.It("About: {0}", name) : Say.It("About: {0} ({1})", name, Say.It(role.Name));
		}

		string Ago(long tick)
		{
			var minutes = Business.State.Tick - tick;
			if (minutes < 60) return Say.It("just now");
			var days = Business.State.Tick / Business.DayTicks - tick / Business.DayTicks;
			return days == 0 ? Say.It("today") : days == 1 ? Say.It("yesterday") : Say.It("{0} days ago", days);
		}

		// ---- The look of the game for the page ----

		RectTransform ISocialSkin.Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner) =>
			_kit.Card(name, parent, x, y, width, height, colour, corner);

		Text ISocialSkin.Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor, bool bold, bool wrap) =>
			_kit.Text(parent, text, x, y, width, height, size, colour, anchor, bold, wrap);

		Button ISocialSkin.Button(Transform parent, string name, string text, float x, float y, float width, float height, bool primary, int size, Action onClick)
		{
			var button = _kit.Button(parent, text, x, y, width, height, primary ? UiKit.Look.Primary : UiKit.Look.Quiet, onClick, size);
			button.name = name;
			return button;
		}
	}
}
