using System;
using System.Collections.Generic;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.TopDown;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Everything on the screen: the numbers on top, the places at the bottom, one open panel, messages and what floats over the shop.</summary>
	public sealed class GameScreens : MonoBehaviour
	{
		public CoffeeShopGame Game;
		public OverheadCamera Overhead;
		public Camera Lens;

		public enum Place { None, Work, Shop, Team, Software, Interior, Reports, Menu, Page }

		static readonly Place[] Places = { Place.Work, Place.Shop, Place.Team, Place.Software, Place.Interior, Place.Page, Place.Reports, Place.Menu };

		public Place Current { get; private set; }

		UiKit _kit;
		readonly Dictionary<Place, Button> _nav = new Dictionary<Place, Button>();
		RectTransform _safe;
		RectTransform _panel;
		RectTransform _goals;
		RectTransform _message;
		RectTransform _alert;
		string _alertId;
		PagePanel _page;
		Panels _panels;
		Floaters _floaters;
		PlayScreen _play;
		RectTransform _bar, _zoom;
		bool Playing => Game.Play.Playing;
		Action _panelLive;

		RectTransform _other;
		Text _otherText;
		Text _cash, _today, _clock, _status, _date, _next, _rating, _condition;
		double _shownCash;
		Rect _lastSafe;
		float _nextLive, _nextNews;

		void Start()
		{
			_kit = new UiKit();
			UiBuilder.EnsureEventSystem(transform);
			var canvas = UiBuilder.CreateCanvas(transform, "Screens");
			// One unit is always 1/1080 of the height: a wide phone gets more room, not smaller text.
			canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;

			var pad = UiBuilder.Box("CameraPad", canvas.transform, Vector2.zero, Vector2.one, Color.clear).AddComponent<CameraPad>();
			pad.Camera = Overhead;
			pad.Lens = Lens;

			_floaters = new Floaters(_kit, (RectTransform)canvas.transform, Lens);

			var safe = new GameObject("SafeArea", typeof(RectTransform));
			safe.transform.SetParent(canvas.transform, false);
			_safe = (RectTransform)safe.transform;
			FitSafeArea();

			_kit.Clicked = () => Game.Sounds.Play(ShopSound.Click);
			_page = new PagePanel(_kit, Game, PhotoBooth.Create(Game, Lens));
			_panels = new Panels(_kit, Game, _page);
			BuildTop();
			BuildPlaces(pad);
			_play = new PlayScreen(_kit, Game, Lens, canvas.transform, _safe);
			Game.Play.Started += () => ShowManaging(false);
			Game.Play.Ended += ShowShift;

			_shownCash = Game.Business.State.Cash;
			Game.Changed += Rebuild;
			Game.CameBack += ShowAway;
			Game.DayFinished += ShowDay;
			Game.ClosedByGame += reason => ShowMessage("The shop is closed", Say.Reason(reason), "Go to the shop", () => Open(Place.Shop));
			Game.Crowd.OrderHanded += (sale, place) => _floaters.Rise(UiKit.Signed(sale.Amount), place + Vector3.up * 1.9f, Palette.Brand);
			Game.Crowd.TurnedAway += place => _floaters.Rise(Say.It("Queue too long"), place + Vector3.up * 1.9f, Palette.Danger);

			Game.Crowd.Greeted += (guest, place) => _floaters.Rise(Say.It(guest.Name) + ": " + Say.It("Hello!"), place + Vector3.up * 1.9f, Palette.Brand);
			Game.Crowd.GaveUp += place => _floaters.Rise(Say.It("Waited too long"), place + Vector3.up * 1.9f, Palette.Danger);
			Game.Reviewed += review =>
			{
				if (Playing || Current != Place.None || !review.Bad || Time.unscaledTime < _nextNews) return;
				_nextNews = Time.unscaledTime + 20f;
				_floaters.Banner(Say.It("New review: {0}. {1}", Say.It("{0} of 5", review.Stars), PagePanel.About(review)), Palette.Danger);
			};
			Game.Crowd.RanOff += (sale, place) => _floaters.Rise(Say.It("Did not pay {0}", UiKit.Money(sale.Amount)), place + Vector3.up * 1.9f, Palette.Danger);
			Game.Crowd.Stolen += (activity, place) =>
			{
				_floaters.Rise(Say.It("Thief! {0}", UiKit.Money(activity.Money)), place + Vector3.up * 1.9f, Palette.Danger);
				Game.Sounds.Play(ShopSound.No);
			};
			Game.Crowd.Brought += (delivery, place) => _floaters.Rise(Say.It("Goods for {0}", UiKit.Money(delivery.Total())), place + Vector3.up * 1.9f, Palette.Brand);
			Game.FailureHappened += ShowFailure;
			Game.OutsideHappened += activity =>
			{
				if (activity.Kind == ActivityIds.GoalReached && Game.Company.Shops[0].Won)
				{
					ShowWon();
					return;
				}
				if (Playing) return;
				_nextNews = Time.unscaledTime + 8f;
				_floaters.Banner(JournalTexts.Title(activity) + (activity.PersonName != null ? ": " + Say.It(activity.PersonName) : "") + (activity.Money < 0 ? "  " + UiKit.Money(activity.Money) : ""), activity.Negative ? Palette.Danger : Palette.Good);
			};
			Game.OtherClosed += reason => ShowMessage("The other shop is closed", Say.Reason(reason), "Go to the other shop", () => Game.GoToOther());
			Game.Restarted += ShowWelcome;
			Game.Claimed += money => _floaters.Banner(money > 0 ? Say.It("Came back: {0}", UiKit.Money(money)) : Say.It("Nothing came back"), money > 0 ? Palette.Good : Palette.Danger);
			Rebuild();
			if (Game.IsNew) ShowWelcome();
			else if (!Game.CanSave) ShowMessage("Please update the game", "Your business was saved by a newer version. It is safe, but this version cannot open it and nothing you do now will be saved.", "I understand", null);
			else if (Game.Business.State.ClosedReason != null) ShowMessage("The shop is closed", Say.Reason(Game.Business.State.ClosedReason), "Go to the shop", () => Open(Place.Shop));
		}

		void FitSafeArea()
		{
			_lastSafe = Screen.safeArea;
			_safe.anchorMin = new Vector2(_lastSafe.xMin / Screen.width, _lastSafe.yMin / Screen.height);
			_safe.anchorMax = new Vector2(_lastSafe.xMax / Screen.width, _lastSafe.yMax / Screen.height);
			_safe.offsetMin = _safe.offsetMax = Vector2.zero;
		}

		// ---- Always visible ----

		void BuildTop()
		{
			var money = _kit.Card("Money", _safe, 24, 24, 380, 108, Palette.Cream);
			_cash = _kit.Text(money, "", 26, 10, 330, 54, 44, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_today = _kit.Text(money, "", 26, 62, 330, 34, 24, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			var clock = _kit.Card("Clock", _safe, 0, 24, 400, 164, Palette.Cream);
			clock.anchorMin = clock.anchorMax = clock.pivot = new Vector2(0.5f, 1f);
			clock.anchoredPosition = new Vector2(0f, -24f);
			_clock = _kit.Text(clock, "", 0, 10, 400, 54, 36, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			_status = _kit.Text(clock, "", 20, 62, 360, 34, 24, Palette.Muted, TextAnchor.MiddleCenter, false, false);

			_date = _kit.Text(clock, "", 16, 94, 368, 30, 21, Palette.Ink, TextAnchor.MiddleCenter, false, false);
			_next = _kit.Text(clock, "", 16, 123, 368, 30, 21, Palette.Brand, TextAnchor.MiddleCenter, true, false);

			var rating = _kit.Card("Rating", _safe, 0, 24, 400, 108, Palette.Cream);
			rating.anchorMin = rating.anchorMax = rating.pivot = Vector2.one;
			rating.anchoredPosition = new Vector2(-24f, -24f);
			_rating = _kit.Text(rating, "", 26, 10, 350, 54, 36, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_condition = _kit.Text(rating, "", 26, 62, 350, 34, 24, Palette.Muted, TextAnchor.MiddleLeft, false, false);
		}

		void BuildPlaces(CameraPad pad)
		{
			const float width = 166f;
			const float gap = 10f;
			var bar = _bar = _kit.Card("Places", _safe, 0, 0, Places.Length * (width + gap) + gap, 96, Palette.Cream);
			bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
			bar.anchoredPosition = new Vector2(0f, 20f);
			for (var i = 0; i < Places.Length; i++)
			{
				var place = Places[i];
				_nav[place] = _kit.Button(bar, place.ToString(), gap + i * (width + gap), 12, width, 72, UiKit.Look.Quiet, () => Open(Current == place ? Place.None : place), 28);
			}

			if (!CameraPad.IsTouch) return;
			// Pinching works too, but one thumb is often all there is.
			var zoom = _zoom = _kit.Card("Zoom", _safe, 0, 0, 88, 176, Palette.Cream);
			zoom.anchorMin = zoom.anchorMax = zoom.pivot = Vector2.zero;
			zoom.anchoredPosition = new Vector2(24f, 140f);
			_kit.Button(zoom, "+", 8, 8, 72, 76, UiKit.Look.Quiet, () => pad.Zoom(-3f), 40);
			_kit.Button(zoom, "-", 8, 92, 72, 76, UiKit.Look.Quiet, () => pad.Zoom(3f), 40);
		}

		/// <summary>In first person the panels of the owner make room for the shop.</summary>
		void ShowManaging(bool on)
		{
			_bar.gameObject.SetActive(on);
			if (_zoom != null) _zoom.gameObject.SetActive(on);
			Open(Place.None);
		}

		void ShowShift(ShiftSummary shift)
		{
			ShowManaging(true);
			if (shift.Tasks == 0) return;
			var known = string.Join(", ", shift.Mastered.ConvertAll(s => Say.It(s.Name)));
			var lines = Say.It("Role: {0}", Say.It(Catalog.Role(shift.RoleId).Name)) + "\n" + Say.It("Tasks done: {0}", shift.Tasks) + "\n" + Say.It("Quality: {0}%", Math.Round(shift.Quality * 100));
			if (shift.Money > 0) lines += "\n" + Say.It("Sales and tips by your hands: {0}", UiKit.Money(shift.Money));
			if (shift.Desserts > 0) lines += "\n" + Say.It("Fresh desserts: {0}", shift.Desserts);
			if (shift.Minutes > 0) lines += "\n" + Say.It("Your work lasts for {0} min in the shop", shift.Minutes);
			if (shift.Clean > 0) lines += "\n" + Say.It("The shop is {0}% cleaner", Math.Round(shift.Clean * 100));
			if (known.Length > 0) lines += "\n" + Say.It("Now you do it without help: {0}", known);
			ShowMessage("Your shift is over", lines, "Back to the business", null);
		}

		// ---- Panels ----

		public void Open(Place place)
		{
			Current = place;
			Rebuild();
		}

		void Rebuild()
		{
			if (_panel != null) Destroy(_panel.gameObject);
			_panel = null;
			_panelLive = null;
			foreach (var pair in _nav) UiKit.SetState(pair.Value, true, pair.Key == Current ? UiKit.Look.Primary : UiKit.Look.Quiet, NameOf(pair.Key));

			if (Current != Place.None)
			{
				_panel = _kit.Card("Panel", _safe, 0, 0, Panels.Width, Panels.Height, Palette.Cream);
				_panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.one;
				_panel.anchoredPosition = new Vector2(-24f, -148f);
				_panelLive = _panels.Fill(Current, _panel, Rebuild);
				var close = _kit.Button(_panel, "X", Panels.Width - 84, 20, 60, 60, UiKit.Look.Quiet, () => Open(Place.None), 26);
				close.transform.SetAsLastSibling();
			}
			BuildGoals();
			BuildOther();
			_panelLive?.Invoke();
			// The message, when there is one, stays above everything.
			if (_message != null) _message.SetAsLastSibling();
		}

		/// <summary>The first steps, until the business stands on its own.</summary>
		void BuildGoals()
		{
			if (_goals != null) Destroy(_goals.gameObject);
			_goals = null;
			if (Playing) return;
			var business = Game.Business;
			var steps = new (string text, bool done, Place place)[]
			{
				("Choose an interior", business.CurrentInterior != null, Place.Interior),
				("Choose a Waiter Cloud plan", business.HasSoftware(SoftwareIds.Pos), Place.Software),
				("Open the shop", business.State.Open || business.State.Total.Served > 0, Place.Shop),
				("Hire your first barista", business.Count(RoleIds.Barista) > 0, Place.Team),
			};
			var next = Array.FindIndex(steps, s => !s.done);
			if (next < 0) return;

			_goals = _kit.Card("FirstSteps", _safe, 24, LeftTop, 380, 78 + steps.Length * 60, Palette.Cream);
			_kit.Text(_goals, "First steps", 26, 14, 330, 44, 28, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			for (var i = 0; i < steps.Length; i++)
			{
				var step = steps[i];
				var y = 64 + i * 60;
				if (i == next)
				{
					_kit.Button(_goals, step.text, 18, y, 344, 52, UiKit.Look.Accent, () => Open(step.place), 25);
					continue;
				}
				var dot = UiBuilder.Box("Dot", _goals, Vector2.up, Vector2.up, step.done ? Palette.Good : Palette.Disabled);
				dot.GetComponent<Image>().sprite = UiShapes.Circle(step.done);
				UiKit.Place(dot, 28, y + 15, 22, 22);
				_kit.Text(_goals, step.text, 64, y, 300, 52, 25, step.done ? Palette.Muted : Palette.Ink, TextAnchor.MiddleLeft, false, false);
			}
		}

		// ---- Messages ----

		void ShowWelcome()
		{
			_startSource = Game.Business.State.Source;
			_startLevel = Game.Business.State.Level;
			ShowStart();
		}

		string _startSource, _startLevel;

		/// <summary>Whose money, and how close to a real start.</summary>
		void ShowStart()
		{
			const float width = 1000f, inner = width - 96f, third = (inner - 32f) / 3f;
			var card = Message("Your first coffee shop", width, 720);
			var money = Business.MoneyOf(_startSource, _startLevel);
			_kit.Text(card, Say.It("You have {0} and an empty room.\n\nChoose how it looks, buy a till, open the door and hire your team. One second is one minute in the shop, and the business keeps running when the game is closed.", UiKit.Money(money.All)), 48, 92, inner, 170, 25, Palette.Ink, TextAnchor.UpperLeft);

			void Choice(string title, float y, string[] ids, string chosen, Func<string, string> name, Func<string, string> about, Action<string> choose)
			{
				_kit.Text(card, title, 48, y, inner, 32, 24, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				for (var i = 0; i < ids.Length; i++)
				{
					var id = ids[i];
					_kit.Button(card, name(id), 48 + i * (third + 16f), y + 36, third, 54, id == chosen ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
					{
						choose(id);
						Game.ChooseStart(_startSource, _startLevel);
						ShowStart();
					}, 25).name = "Start " + id;
				}
				_kit.Text(card, about(chosen), 48, y + 94, inner, 34, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			}
			Choice("Whose money?", 270, SourceIds.All, _startSource, SourceName, id => id == SourceIds.Loan ? Say.It("The bank gives {0} at {1}% a year, and you pay back for {2} months.", UiKit.Money(money.Other), Math.Round(Business.GoodRate * 100), Business.LoanMonths) : id == SourceIds.Partner ? Say.It("A partner gives {0} and gets {1}% of the profit of each month.", UiKit.Money(money.Other), Math.Round(Business.PartnerShare * 100)) : Say.It("Nobody waits for your money."), id => _startSource = id);
			Choice("How real?", 412, LevelIds.All, _startLevel, LevelName, id => money.Opening > 0 ? Say.It("Repairs, papers and the deposit cost {0} on the day of the opening.", UiKit.Money(money.Opening)) : Say.It("The room is ready, and nothing costs extra."), id => _startLevel = id);
			_kit.Button(card, "Choose an interior", 48, 612, inner, 76, UiKit.Look.Primary, () =>
			{
				CloseMessage();
				Open(Place.Interior);
			}, 30);
		}

		static string SourceName(string id) => id == SourceIds.Loan ? "A loan" : id == SourceIds.Partner ? "A partner" : "Own savings";
		static string LevelName(string id) => id == LevelIds.Hard ? "Hard" : id == LevelIds.Normal ? "Medium" : "Easy";

		/// <summary>The cards on the left begin under the money, and under the other shop when there is one.</summary>
		float LeftTop => Game.Company.Other == null ? 148 : 268;

		/// <summary>With two shops: how the other one is, and the way there.</summary>
		void BuildOther()
		{
			if (_other != null) Destroy(_other.gameObject);
			_other = null;
			_otherText = null;
			if (Playing || Game.Company.Other == null) return;
			_other = _kit.Card("Other", _safe, 24, 148, 380, 108, Palette.Cream);
			_otherText = _kit.Text(_other, "", 24, 6, 332, 36, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Button(_other, Say.It("Go to: {0}", Say.It(Game.Company.Other.Location.Name)), 18, 44, 344, 52, UiKit.Look.Quiet, () => Game.GoToOther(), 23).name = "Go to the other";
			ShowOther();
		}

		void ShowOther()
		{
			var other = Game.Company.Other;
			if (_otherText == null || other == null) return;
			UiBuilder.SetText(_otherText, other.State.Open ? Say.It("Other shop: today {0}", UiKit.Signed(other.State.Today.Profit)) : Say.It("The other shop is closed"));
			_otherText.color = other.State.Open ? Palette.Ink : Palette.Danger;
		}

		void ShowWon() => ShowMessage("You did it!", "Every goal is reached: a shop that earns, no debts, a rating of 4.5 and a second door. The business goes on as long as you like.", "Back to the business", null);

		void ShowAway(AwayReport report)
		{
			var card = Message("While you were away", 760, 740);
			_kit.Text(card, Say.It("{0} passed. Business days: {1}.", UiKit.Duration(report.Away), UiKit.Whole(report.Days)), 48, 92, 664, 40, 28, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			var rows = new (string name, string value, Color colour)[]
			{
				("Customers served", UiKit.Whole(report.Result.Served), Palette.Ink),
				("Left without coffee", UiKit.Whole(report.Result.Lost), report.Result.Lost > 0 ? Palette.Danger : Palette.Ink),
				("Sales", UiKit.Money(report.Result.Sales), Palette.Ink),
				("Thrown away", UiKit.Money(-report.Result.Waste), Palette.Ink),
				("Costs", UiKit.Money(-report.Result.Costs), Palette.Ink),
				("Failures and theft", Say.It("{0} cases, {1}", UiKit.Whole(report.Result.Failures), UiKit.Money(-report.Result.Losses)), report.Result.Failures > 0 ? Palette.Danger : Palette.Ink),
				report.Other != null ? ("Profit of the other shop", UiKit.Signed(report.Other.Profit), report.Other.Profit < 0 ? Palette.Danger : Palette.Ink) : ("Rating", Say.It("{0} to {1}", report.RatingBefore.ToString("0.0"), report.RatingAfter.ToString("0.0")), Palette.Ink),
				("Reviews", Say.It("{0} good, {1} bad", report.GoodReviews, report.BadReviews), report.BadReviews > report.GoodReviews ? Palette.Danger : Palette.Ink),
			};
			for (var i = 0; i < rows.Length; i++)
			{
				_kit.Text(card, rows[i].name, 48, 146 + i * 45, 380, 43, 28, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, rows[i].value, 412, 146 + i * 45, 300, 43, 28, rows[i].colour, TextAnchor.MiddleRight, true, false);
			}
			_kit.Card("Line", card, 48, 508, 664, 3, Palette.Line, 0.1f);
			var profit = report.Result.Profit;
			_kit.Text(card, profit >= 0 ? "You earned" : "You lost", 48, 524, 300, 70, 34, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, UiKit.Signed(profit), 312, 524, 400, 70, 48, profit >= 0 ? Palette.Good : Palette.Danger, TextAnchor.MiddleRight, true, false);
			_kit.Button(card, report.OtherClosed ? "The other shop is closed: go there" : report.ClosedReason == null ? "Back to work" : "The shop is closed: see why", 48, 626, 664, 76, UiKit.Look.Primary, () =>
			{
				CloseMessage();
				if (report.Won) ShowWon();
				if (report.OtherClosed) Game.GoToOther();
				if (report.ClosedReason != null) ShowMessage("The shop is closed", Say.Reason(report.ClosedReason), "Go to the shop", () => Open(Place.Shop));
			}, 30);
			Game.Sounds.Play(ShopSound.DayEnd);
		}

		/// <summary>A program reports a failure. What no program sees only makes the money less.</summary>
		void ShowFailure(Activity activity, bool recorded)
		{
			if (Playing || !recorded || Current != Place.None || Time.unscaledTime < _nextNews) return;
			_nextNews = Time.unscaledTime + 12f;
			_floaters.Banner(JournalTexts.Title(activity) + "  " + UiKit.Money(activity.Money), Palette.Danger);
		}

		void ShowDay(Ledger day)
		{
			_floaters.Banner(Say.It("Day {0} closed: {1}", day.Day, UiKit.Signed(day.Profit)), day.Profit >= 0 ? Palette.Brand : Palette.Danger);
		}

		void ShowMessage(string title, string text, string button, Action then)
		{
			var card = Message(title, 760, 520);
			_kit.Text(card, text, 48, 104, 664, 290, 29, Palette.Ink, TextAnchor.UpperLeft);
			_kit.Button(card, button, 48, 412, 664, 76, UiKit.Look.Primary, () =>
			{
				CloseMessage();
				then?.Invoke();
			}, 30);
		}

		RectTransform Message(string title, float width, float height)
		{
			CloseMessage();
			// The dark back also stops clicks on the shop and the other screens.
			_message = (RectTransform)UiBuilder.Box("Message", _safe.parent, Vector2.zero, Vector2.one, new Color(Palette.BrandDark.r, Palette.BrandDark.g, Palette.BrandDark.b, 0.62f)).transform;
			var card = _kit.Card("Card", _message, 0, 0, width, height, Palette.Cream);
			card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
			card.anchoredPosition = Vector2.zero;
			_kit.Text(card, title, 48, 30, width - 96, 60, 42, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			return card;
		}

		void CloseMessage()
		{
			if (_message != null) Destroy(_message.gameObject);
			_message = null;
		}

		// ---- Every frame ----

		void Update()
		{
			if (_safe == null) return;
			if (Screen.safeArea != _lastSafe) FitSafeArea();
			var input = EngineInput.Default;
			if (_message == null && input.UI.Pause.WasPressedThisFrame())
			{
				if (Playing) _play.TogglePause();
				else Open(Current == Place.None ? Place.Menu : Place.None);
			}
			Overhead.enabled = _message == null && !Playing;
			_play.Update();

			var state = Game.Business.State;
			// Money rolls to its new value instead of jumping.
			_shownCash = Math.Abs(state.Cash - _shownCash) < 1 ? state.Cash : _shownCash + (state.Cash - _shownCash) * (1 - Math.Exp(-9 * Time.unscaledDeltaTime));
			UiBuilder.SetText(_cash, UiKit.Money(_shownCash));
			_cash.color = state.Cash < 0 ? Palette.Danger : Palette.Ink;

			if (Time.unscaledTime >= _nextLive)
			{
				_nextLive = Time.unscaledTime + 0.25f;
				ShowNumbers(state);
				ShowOther();
				ShowAlert();
				_panelLive?.Invoke();
			}
			_floaters.Update(Game.Staff.Tags);
		}

		/// <summary>Somebody of the team does nothing: the owner can call them back at once.</summary>
		void ShowAlert()
		{
			var idle = Playing || Game.Business.Idle.Count == 0 ? null : Game.Business.Idle[0];
			if (_alertId == idle?.Id) return;
			_alertId = idle?.Id;
			if (_alert != null) Destroy(_alert.gameObject);
			_alert = null;
			if (idle == null) return;
			_alert = _kit.Card("Alert", _safe, 24, LeftTop + (_goals == null ? 0 : 332), 380, 164, Palette.Cream);
			_kit.Text(_alert, Say.It("{0}: on the phone", Say.It(idle.Name)), 24, 10, 332, 38, 26, Palette.Danger, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_alert, idle.RoleId == RoleIds.Barista || idle.RoleId == RoleIds.Cashier ? "The queue stands still and guests leave." : "The work is not done now.", 24, 48, 332, 34, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Button(_alert, "Back to work, please!", 18, 92, 344, 56, UiKit.Look.Accent, () => Game.Talk(idle.Id), 25).name = "Call back";
			if (_message != null) _message.SetAsLastSibling();
		}

		/// <summary>The buttons of the page and of the software tell how many reviews and failures are new.</summary>
		string NameOf(Place place)
		{
			var unseen = Game.Business.State.Reviews.Unseen;
			if (place == Place.Page && unseen > 0) return Say.It("Page ({0})", unseen);
			if (place == Place.Shop && Game.Business.SomethingRunsOut) return Say.It("Shop (!)");
			var failures = Game.Business.State.Journal.UnseenFailures;
			return place == Place.Software && failures > 0 ? Say.It("Software ({0})", failures) : place.ToString();
		}

		void ShowNumbers(BusinessState state)
		{
			var business = Game.Business;
			UiBuilder.SetText(_nav[Place.Page].GetComponentInChildren<Text>(), Say.It(NameOf(Place.Page)));
			UiKit.SetState(_nav[Place.Shop], true, Current == Place.Shop ? UiKit.Look.Primary : business.SomethingRunsOut ? UiKit.Look.Danger : UiKit.Look.Quiet, NameOf(Place.Shop));
			UiBuilder.SetText(_nav[Place.Software].GetComponentInChildren<Text>(), Say.It(NameOf(Place.Software)));
			UiBuilder.SetText(_today, Say.It("Today {0}", UiKit.Signed(state.Today.Profit)));
			UiBuilder.SetText(_clock, Say.It("Day {0}", business.Day) + "   " + UiKit.Clock(business.ClockHours));
			UiBuilder.SetText(_status, !state.Open ? Say.It("Closed") : business.Moving ? Say.It("Moving: opens on day {0}", state.ReadyDay) : business.IsNight ? Say.It("Night: opens at 08:00") : business.SupplyNow == Supply.Closed ? Say.It(business.NoPowerNow ? "No power: the doors are closed" : "No water: the doors are closed") : business.SupplyNow == Supply.Candles ? Say.It("Open by candlelight, {0} waiting", state.Queue) : state.Queue == 0 ? Say.It("Open, no queue") : Say.It("Open, {0} waiting", state.Queue));
			UiBuilder.SetText(_date, OutsideTexts.Today(business));
			UiBuilder.SetText(_next, OutsideTexts.Next(business, out var bad));
			_next.color = bad ? Palette.Danger : Palette.Brand;
			UiBuilder.SetText(_rating, Say.It("Rating {0} / 5", state.Rating.ToString("0.0")));
			UiBuilder.SetText(_condition, Say.It("Clean {0}%   Served {1}", Math.Round(state.Cleanliness * 100), UiKit.Whole(state.Today.Served)));
		}
	}
}
