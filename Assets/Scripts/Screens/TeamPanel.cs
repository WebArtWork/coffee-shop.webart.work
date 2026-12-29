using System;
using System.Collections.Generic;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Who works here, who looks for a job, and the plan of the week.</summary>
	public sealed class TeamPanel
	{
		const float Left = 32f;
		const float Inner = Panels.Width - Left * 2f;
		/// <summary>People on one page of the week.</summary>
		const int Rows = 10;

		static readonly string[] Days = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		string _role = RoleIds.Barista;
		enum Tab { Kamianets, People, Week }

		/// <summary>IT Kamianets stands first, but opens only when it can do something.</summary>
		Tab _tab = Tab.People;
		int _page;

		Business Business => _game.Business;

		public TeamPanel(UiKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, Action rebuild)
		{
			_kit.Text(panel, "Team", Left, 18, 640, 48, 38, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, _tab == Tab.Week ? "Mornings and evenings of this week. Tap to change." : _tab == Tab.Kamianets ? "People, businesses and jobs of the city in one place." : "While a place is empty, you do that work yourself.", Left, 66, 660, 34, 23, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			const float third = (Inner - 16f) / 3f;
			void Add(Tab tab, string text, string name) => _kit.Button(panel, text, Left + (int)tab * (third + 8f), 108, third, 46, _tab == tab ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Show(tab), 24).name = name;
			void Show(Tab tab)
			{
				_tab = tab;
				rebuild();
			}
			Add(Tab.Kamianets, "IT Kamianets", "Team kamianets");
			Add(Tab.People, "People", "Team people");
			Add(Tab.Week, "Week", "Team week");
			if (_tab == Tab.Week) return Week(panel, rebuild);
			if (_tab == Tab.People) return People(panel, rebuild);
			KamianetsPanel.Fill(_kit, panel, Left, 164, Inner, () => Show(Tab.People));
			return null;
		}

		// ---- People ----

		Action People(RectTransform panel, Action rebuild)
		{
			for (var i = 0; i < Catalog.Roles.Count; i++)
			{
				var role = Catalog.Roles[i];
				var button = _kit.Button(panel, Say.It(role.Name) + "\n" + Say.It("{0} of {1}", Business.Count(role.Id), Business.TeamLimit(role)), Left, 164 + i * 69, 178, 64, role.Id == _role ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					_role = role.Id;
					rebuild();
				}, 21);
				button.name = "Role " + role.Id;
			}

			var chosen = Catalog.Role(_role);
			const float x = Left + 190f;
			const float width = Inner - 190f;
			var play = _kit.Button(panel, "Play", x + width - 128, 162, 128, 44, UiKit.Look.Accent, () => _game.StartShift(chosen.Id), 24);
			play.name = "Play as " + chosen.Id;
			_kit.Text(panel, chosen.Name, x, 162, width - 140, 42, 30, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, chosen.Duty, x, 206, width, 50, 21, Palette.Ink, TextAnchor.UpperLeft);
			_kit.Text(panel, chosen.Effect, x, 258, width, 50, 21, Palette.Good, TextAnchor.UpperLeft, true);

			_kit.Text(panel, Say.It("Learns: {0}", Say.It(chosen.Subjects)), x, 306, width, 24, 17, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			var y = 330f;
			var live = new List<Action> { () => UiKit.SetState(play, Business.WhyNotWork(chosen.Id) == null, UiKit.Look.Accent, "Play") };
			var hired = Business.State.Team.FindAll(e => e.RoleId == _role);
			if (hired.Count > 0)
			{
				_kit.Text(panel, "Works here", x, y, width, 30, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				y += 32f;
				foreach (var employee in hired)
				{
					live.Add(Hired(panel, employee, x, y, width));
					y += 66f;
				}
				if (Business.CanChangeContract(_role)) y = Contracts(panel, hired[0], x, y, width);
				y += 4f;
			}

			if (hired.Count < Business.TeamLimit(chosen))
			{
				_kit.Text(panel, "Looking for a job", x, y, width, 30, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				y += 32f;
				foreach (var candidate in Business.Candidates(_role))
				{
					if (y + 54f > Panels.Height - 14f) break;
					var card = Card(panel, candidate, x, y, width, 54f);
					_kit.Text(card, candidate.StartDay <= Business.Day ? Say.It("Starts today") : Say.It("Starts on day {0}", candidate.StartDay), 266, 0, 146, 54, 19, Palette.Muted);
					var button = _kit.Button(card, "Hire", width - 122, 6, 114, 42, UiKit.Look.Primary, () => _game.Hire(candidate), 23);
					button.name = "Hire " + candidate.Id;
					live.Add(() => UiKit.SetState(button, Business.WhyNotHire(candidate.RoleId) == null, UiKit.Look.Primary, "Hire"));
					y += 60f;
				}
			}
			var day = Business.Day;
			return () =>
			{
				// Tomorrow other people look for a job.
				if (Business.Day != day) rebuild();
				else foreach (var action in live) action();
			};
		}

		static readonly string[] ContractNames = { "Full time", "Half time", "From outside" };
		static readonly string[] ContractTexts = { "Five days a week, the whole wage and social tax.", "Half the wage and social tax for more than half of the work.", "A company does it: every day, a small price, no social tax, but less effect." };

		/// <summary>How somebody works who does not have to stand at the counter.</summary>
		float Contracts(RectTransform panel, Employee person, float x, float y, float width)
		{
			var third = (width - 12f) / 3f;
			for (var i = 0; i < ContractNames.Length; i++)
			{
				var contract = (Contract)i;
				_kit.Button(panel, ContractNames[i], x + i * (third + 6f), y, third, 40, person.Contract == contract ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetContract(person.Id, contract), 19).name = "Contract " + i;
			}
			_kit.Text(panel, ContractTexts[(int)person.Contract], x, y + 42, width, 44, 17, Palette.Muted, TextAnchor.UpperLeft);
			return y + 86f;
		}

		RectTransform Card(RectTransform panel, Employee person, float x, float y, float width, float height)
		{
			var card = _kit.Card("Person", panel, x, y, width, height, Palette.Oat, 0.6f);
			_kit.Text(card, person.Name, 14, height / 2 - 27, 128, 28, 22, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, Say.It("{0} a day", UiKit.Money(Business.PriceOf(person))), 14, height / 2, 128, 26, 18, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Text(card, Say.It("Skill {0}%", Math.Round(person.Skill * 100)), 144, height / 2 - 27, 118, 28, 19, person.Skill >= 1.05 ? Palette.Good : person.Skill < 0.9 ? Palette.Danger : Palette.Ink, TextAnchor.MiddleLeft, true, false);
			return card;
		}

		Action Hired(RectTransform panel, Employee person, float x, float y, float width)
		{
			var card = Card(panel, person, x, y, width, 60f);
			var mood = _kit.Text(card, "", 144, 30, 118, 26, 19, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var state = _kit.Text(card, "", 266, 3, 102, 54, 18, Palette.Muted);
			var talk = _kit.Button(card, "Talk", width - 176, 9, 86, 42, UiKit.Look.Quiet, () =>
			{
				if (Pays(person)) _game.Raise(person.Id);
				else _game.Talk(person.Id);
			}, 19);
			talk.name = "Talk " + person.Id;
			_kit.Button(card, "Let go", width - 86, 9, 80, 42, UiKit.Look.Quiet, () => _game.LetGo(person.Id), 19);
			return () =>
			{
				UiBuilder.SetText(mood, person.Contract == Contract.Outsourced ? "" : Say.It("Mood {0}%", Math.Round(person.Mood * 100)));
				mood.color = person.Mood >= Business.GoodMood ? Palette.Good : Business.LooksTired(person) ? Palette.Danger : Palette.Ink;
				var (text, bad) = About(person);
				UiBuilder.SetText(state, text);
				state.color = bad ? Palette.Danger : Palette.Muted;
				var helps = Business.TalkHelps(person);
				if (Pays(person)) UiKit.SetState(talk, true, UiKit.Look.Accent, "Raise");
				else UiKit.SetState(talk, helps, Business.IsIdle(person) ? UiKit.Look.Accent : UiKit.Look.Quiet, helps ? "Talk" : "Talked");
			};
		}

		/// <summary>The button pays more instead of talking. Somebody on a pause is called back first.</summary>
		bool Pays(Employee person) => Business.WantsRaise(person) && !Business.IsIdle(person);

		/// <summary>The most important thing about somebody now.</summary>
		(string Text, bool Bad) About(Employee person)
		{
			var business = Business;
			if (business.IsIdle(person)) return (Say.It("On the phone"), true);
			if (person.LeavingDay > 0) return (Say.It("Leaves on day {0}", person.LeavingDay), true);
			if (person.StartDay > business.Day) return (Say.It("Starts on day {0}", person.StartDay), false);
			if (person.SickUntil >= business.Day) return (Say.It("Ill until day {0}", person.SickUntil), true);
			if (Business.WantsRaise(person)) return (Say.It("Wants {0} a day", UiKit.Money(Business.FairWage(person))), true);
			if (person.Contract == Contract.Outsourced) return (Say.It("Works from outside"), false);
			if (!business.IsHere(person)) return (Say.It("Has time off"), false);
			var score = business.State.Reviews.ScoreOf(person.Id);
			return score.Count == 0 ? (Say.It("At work"), false) : (Say.It("Reviews: +{0} -{1}", score.Good, score.Bad), score.Bad > score.Good);
		}

		// ---- The week ----

		Action Week(RectTransform panel, Action rebuild)
		{
			const float names = 206f;
			const float cell = 31f;
			const float dayWidth = cell * 2 + 4f;
			var team = new List<Employee>();
			foreach (var role in Catalog.Roles)
				foreach (var person in Business.State.Team)
					if (person.RoleId == role.Id) team.Add(person);
			var pages = Math.Max(1, (team.Count + Rows - 1) / Rows);
			_page %= pages;

			var today = (int)((Business.Day - 1) % 7);
			for (var day = 0; day < 7; day++)
				_kit.Text(panel, Days[day], Left + names + day * dayWidth, 160, cell * 2, 28, 19, day == today ? Palette.Brand : Palette.Muted, TextAnchor.MiddleCenter, day == today, false);
			_kit.Text(panel, "Hours", Left + names + 7 * dayWidth, 160, Inner - names - 7 * dayWidth, 28, 18, Palette.Muted, TextAnchor.MiddleRight, false, false);

			for (var i = 0; i < Math.Min(Rows, team.Count - _page * Rows); i++) Row(panel, team[_page * Rows + i], 190 + i * 41, names, cell, dayWidth, rebuild);
			if (team.Count == 0) _kit.Text(panel, "Nobody works here yet.", Left, 196, Inner, 40, 22, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			const float y = 190f + Rows * 41f + 4f;
			var empty = Say.It("Shifts without a barista: {0}, without a cashier: {1}. You work then.", Business.EmptyShifts(RoleIds.Barista), Business.EmptyShifts(RoleIds.Cashier));
			_kit.Text(panel, empty, Left, y, pages > 1 ? Inner - 120 : Inner, 30, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			if (pages > 1) _kit.Button(panel, Say.It("Page {0} of {1}", _page + 1, pages), Left + Inner - 112, y - 2, 112, 34, UiKit.Look.Quiet, () => { _page++; rebuild(); }, 18).name = "Team page";
			var wages = _kit.Text(panel, "", Left, y + 32, Inner, 30, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);

			const float half = (Inner - 8f) / 2f;
			var plan = _kit.Button(panel, Business.OwnPlan ? "Plan it for me" : "Planned by itself", Left, y + 70, half, 50, Business.OwnPlan ? UiKit.Look.Accent : UiKit.Look.Quiet, _game.PlanByItself, 22);
			plan.name = "Plan it for me";
			var cares = Business.State.CareForTeam;
			_kit.Button(panel, cares ? "Raises, new people: by itself" : "Raises, new people: by you", Left + half + 8, y + 70, half, 50, cares ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetCareForTeam(!cares), 20).name = "Care for the team";
			_kit.Text(panel, "Who is left without a raise for two weeks gets unhappy. Who leaves tells it 14 days before.", Left, y + 126, Inner, 30, 18, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			var day0 = Business.Day;
			var version = Business.IdleVersion;
			return () =>
			{
				if (Business.Day != day0 || Business.IdleVersion != version) { rebuild(); return; }
				UiBuilder.SetText(wages, Say.It("Earned and not paid yet: {0}. Pay day: {1}.", UiKit.Money(Business.State.WagesOwed), Business.NextPayDay));
			};
		}

		void Row(RectTransform panel, Employee person, float y, float names, float cell, float dayWidth, Action rebuild)
		{
			var ill = person.SickUntil >= Business.Day;
			_kit.Text(panel, person.Name, Left, y, 92, 37, 20, ill ? Palette.Danger : Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, ill ? Say.It("Ill") : Say.It(Catalog.Role(person.RoleId).Name), Left + 94, y, names - 100, 37, 17, ill ? Palette.Danger : Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var halves = Business.WorksInHalves(person.RoleId);
			for (var day = 0; day < 7; day++)
				for (var part = 0; part < (halves ? 2 : 1); part++)
				{
					var slot = day * 2 + part;
					var works = (person.Week >> slot & 1) != 0;
					var button = _kit.Button(panel, "", Left + names + day * dayWidth + part * cell, y + 2, halves ? cell - 2 : cell * 2 - 2, 34, works ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetShift(person.Id, slot, !works), 16);
					button.name = "Shift " + person.Id + " " + slot;
				}
			var hours = Business.HoursOf(person);
			_kit.Text(panel, UiKit.Whole(Math.Round(hours)), Left + names + 7 * dayWidth, y, Inner - names - 7 * dayWidth, 37, 20, Business.OvertimeOf(person) >= 1 ? Palette.Danger : Palette.Ink, TextAnchor.MiddleRight, true, false);
		}
	}
}
