using System;
using System.Collections.Generic;
using ITKamianets.Engine.Devices;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.Work;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Waiter Cloud where a person at work really looks: an order screen over the coffee machine, a till, a recipe tablet on the
	/// wall, a watch for the cleaner, a tablet for the manager and the owner, and a phone for the others. It shows the task; pressing happens in the shop.
	/// </summary>
	public sealed class RoleDevices
	{
		public enum Kind { Screen, Watch, Tablet, Phone }

		const float TabletWidth = 435f, TabletHeight = 580f, WatchSize = 320f, TabletEdge = 22f, PhoneWidth = 330f, PhoneHeight = 640f, PhoneEdge = 11f, Strap = 12f;

		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		readonly Camera _lens;
		readonly RectTransform _safe;
		readonly TillPad _pad;
		int _padVersion;
		readonly HeldDevice _held = new HeldDevice();
		/// <summary>What changes while a page is open, a few times a second.</summary>
		readonly List<Action> _live = new List<Action>();

		MountedScreen _screen;
		Transform _stand;
		/// <summary>The order screen of the barista turns on its pole to whoever works.</summary>
		bool _turns;
		float _lean;
		Vector3 _front;
		RectTransform _hand, _arrow, _page;
		Text _far;
		object _step;
		string _waiting, _alert;
		bool _guided, _drawnAlert;
		float _alertUntil, _nextLive;

		RolePlay Play => _game.Play;
		RoleJob Job => Play.Job;
		Business Business => _game.Business;

		public RoleDevices(UiKit kit, CoffeeShopGame game, Camera lens, RectTransform safe, TillPad pad)
		{
			_pad = pad;
			_kit = kit;
			_game = game;
			_lens = lens;
			_safe = safe;
			_held.Buzzed += () => _game.Sounds.Play(ShopSound.Buzz);
			game.FailureHappened += (activity, recorded) =>
			{
				if (recorded && Play.Playing && HasAlerts(Play.RoleId)) Alert(JournalTexts.Title(activity) + "  " + UiKit.Money(activity.Money));
			};
		}

		/// <summary>The manager and the owner have a tablet, everybody else takes out a phone.</summary>
		public static bool HasTablet(string roleId) => Of(roleId) == Kind.Tablet;

		/// <summary>Whose tablet tells what went wrong.</summary>
		public static bool HasAlerts(string roleId) => roleId == RoleIds.Manager || roleId == RoleIds.Owner;

		public static Kind Of(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Barista:
				case RoleIds.Cashier:
				case RoleIds.PastryCook: return Kind.Screen;
				case RoleIds.Cleaner: return Kind.Watch;
				case RoleIds.Manager:
				case RoleIds.Owner: return Kind.Tablet;
				default: return Kind.Phone;
			}
		}

		/// <summary>The name of the page on the device of the role.</summary>
		public static string PageOf(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Barista: return "Orders";
				case RoleIds.Cashier: return "Till";
				case RoleIds.PastryCook: return "Recipes";
				case RoleIds.Owner: return "Today";
				case RoleIds.Client: return "Guest";
				case RoleIds.Waiter: return "Tables";
				default: return "Tasks";
			}
		}

		public MountedScreen Screen => _screen;
		/// <summary>The right edge of what is in the hand, so other cards stay beside it; 0 when nothing is up.</summary>
		public float Edge => _hand == null ? 0f : _held.Up * (24f + _hand.sizeDelta.x + 12f);

		void Alert(string text)
		{
			_alert = text;
			_alertUntil = Time.time + 9f;
			_held.Notice(9f);
		}

		public void Open()
		{
			Close();
			switch (Of(Play.RoleId))
			{
				case Kind.Screen: Mount(); break;
				case Kind.Watch: _hand = Hand("Watch", WatchSize, WatchSize, 2.6f); break;
				case Kind.Tablet: _hand = Hand("TabletInHand", TabletWidth, TabletHeight, 1.6f); break;
				default: _hand = Hand("PhoneInHand", PhoneWidth, PhoneHeight, 2.4f); break;
			}
			Draw();
			_held.Notice(6f);
		}

		public void Close()
		{
			_held.PutAway();
			_live.Clear();
			if (_stand != null) UnityEngine.Object.Destroy(_stand.gameObject);
			_stand = null;
			if (_hand != null) UnityEngine.Object.Destroy(_hand.gameObject);
			_screen = null;
			_hand = _arrow = _page = null;
			_far = null;
			_alert = null;
			_alertUntil = 0f;
		}

		// ---- In the room ----

		static readonly Vector2 Units = new Vector2(720f, 520f);

		void Mount()
		{
			var role = Play.RoleId;
			var body = Palette.Paint(_game.Crowd.Basis, Palette.Ink);
			var spot = Array.Find(_game.Layout.Spots, s => s.Id == (role == RoleIds.Barista ? Spot.Machine : role == RoleIds.Cashier ? Spot.Till : Spot.Butter));
			var eye = spot.Stand + Vector3.up * 1.6f;
			var way = spot.transform.position - spot.Stand;
			way.y = 0f;
			way = way.sqrMagnitude < 0.01f ? Vector3.forward : way.normalized;
			_stand = new GameObject("RoleScreenStand").transform;
			_stand.SetParent(_game.transform, false);
			_screen = MountedScreen.Create("RoleScreen", _stand, role == RoleIds.Barista ? 0.86f : role == RoleIds.Cashier ? 0.47f : 0.48f, Units, body);
			Vector3 place;
			var lean = 0f;
			switch (role)
			{
				case RoleIds.Barista:
					// Over the machine, on a pole, so the hands stay free under it.
					place = MountedScreen.PlaceFor(eye, way, 1.15f, out _);
					place.y = 1.94f;
					lean = 9f;
					break;
				case RoleIds.Cashier:
					// The till itself, under the face of the guest and leaned back like a tablet on its foot.
					place = spot.transform.position - way * 0.09f;
					place.y = Mathf.Max(spot.transform.position.y - 0.05f, 1.2f);
					lean = -56f;
					break;
				default:
					// On the wall over the ingredients and under the shelf, where every bowl and bag is in reach.
					place = MountedScreen.PlaceFor(eye, way, 1.2f, out _);
					place.y = 1.33f;
					break;
			}
			_screen.Put(place, role == RoleIds.Cashier ? spot.Stand : place - way, lean);
			(_turns, _lean, _front) = (role == RoleIds.Barista, lean, -way);
			if (role == RoleIds.Barista)
			{
				var bottom = place.y - _screen.Size.y / 2f;
				var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
				pole.name = "Pole";
				UnityEngine.Object.Destroy(pole.GetComponent<Collider>());
				pole.GetComponent<Renderer>().sharedMaterial = body;
				pole.transform.SetParent(_stand);
				pole.transform.SetPositionAndRotation(new Vector3(place.x, (bottom + 1f) / 2f, place.z) + way * 0.09f, Quaternion.identity);
				pole.transform.localScale = new Vector3(0.03f, Mathf.Max(0.02f, (bottom - 1f) / 2f + 0.03f), 0.03f);
			}
		}

		// ---- In the hand ----

		RectTransform Hand(string name, float width, float height, float corner)
		{
			var body = name == "Watch" ? _kit.Card(name, _safe, 0, 0, width, height, Palette.Ink, corner) : Handheld.Shell(_kit, name, _safe, width, height, corner, 4f);
			body.anchorMin = body.anchorMax = body.pivot = Vector2.zero;
			body.GetComponent<Image>().raycastTarget = false;
			body.anchoredPosition = new Vector2(24f, -height - 40f);
			return body;
		}

		// ---- The pages ----

		void Draw()
		{
			_step = Job.Step;
			_waiting = Job.Waiting;
			_guided = Play.Guided;
			_drawnAlert = _alert != null;
			_live.Clear();
			_arrow = null;
			_far = null;
			if (_page != null) UnityEngine.Object.Destroy(_page.gameObject);
			_kit.Crm(true, DrawPage);
		}

		void DrawPage()
		{
			if (_screen != null)
			{
				_page = _kit.Card("DevicePage", _screen.Page, 0, 0, Units.x, Units.y, CrmLook.Back, 0.4f);
				_padVersion = _pad.Version;
				if (Play.RoleId == RoleIds.Cashier)
				{
					_pad.Draw(_page, Units.x, Units.y, false, false);
					return;
				}
				Task(_page, Units.x, Units.y, 30);
				return;
			}
			var kind = Of(Play.RoleId);
			var watch = kind == Kind.Watch;
			var edge = watch ? Strap : kind == Kind.Tablet ? TabletEdge : PhoneEdge;
			var size = _hand.sizeDelta - Vector2.one * edge * 2f;
			_page = _kit.Card("DevicePage", _hand, edge, edge, size.x, size.y, watch ? CrmLook.Ink : CrmLook.Back);
			_page.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / (watch ? 2.2f : kind == Kind.Tablet ? 0.8f : 1.9f);
			if (watch) Watch(_page, size.x);
			else if (kind == Kind.Tablet)
			{
				Task(_page, size.x, size.y, 24);
				Handheld.Dot("Camera", _hand, _hand.sizeDelta.x / 2f - 4f, 9f, 8f, Palette.Muted);
			}
			else
			{
				Task(_page, size.x, size.y, 22);
				Handheld.Dot("Camera", _page, size.x / 2f - 7f, 9f, 14f, Color.black);
				var home = _kit.Card("Home", _page, size.x / 2f - 50f, size.y - 11f, 100f, 5f, Palette.Ink, 0.2f);
				home.GetComponent<Image>().raycastTarget = false;
			}
		}

		/// <summary>The task of the role, or what is known while there is none.</summary>
		void Task(RectTransform page, float width, float height, int size)
		{
			const float edge = 22f;
			var inner = width - edge * 2f;
			// A phone has its camera and the time above the title.
			var phone = Of(Play.RoleId) == Kind.Phone;
			var above = phone ? 26f : 0f;
			var bar = size * 2.2f;
			var header = _kit.Card("Header", page, 0, 0, width, bar + above, Color.white);
			if (phone) header.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / 1.9f;
			_kit.Picture(header, "Logo", "waiter-cloud", phone ? 20 : 12, 7 + above, bar - 14);
			_kit.Text(header, PageOf(Play.RoleId), bar + (phone ? 16 : 8), above, width * (phone ? 0.7f : 0.5f), bar, size, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var corner = phone ? _kit.Text(header, "", 28, 4, 90, 28, 18, Palette.Ink, TextAnchor.MiddleLeft, true, false) : _kit.Text(header, "", width * 0.5f, 0, width * 0.5f - edge, bar, size - 3, CrmLook.Primary, TextAnchor.MiddleRight, true, false);
			var guests = Play.RoleId == RoleIds.Barista || Play.RoleId == RoleIds.Cashier;
			_live.Add(() => UiBuilder.SetText(corner, guests ? Say.It("Queue: {0}", Business.State.Queue) : UiKit.Clock(Business.ClockHours)));

			var y = bar + above + 10f;
			if (_alert != null)
			{
				var alert = _kit.Card("DeviceAlert", page, 12, y, width - 24, 78, Palette.Danger, 0.6f);
				_kit.Text(alert, _alert, 14, 4, width - 52, 70, size, Palette.Cream, TextAnchor.MiddleLeft, true);
				y += 88f;
			}
			var steps = Job.Steps;
			if (steps.Count == 0)
			{
				_kit.Text(page, Job.Waiting, edge, y, inner, size * 5.6f, size, Palette.Ink, TextAnchor.UpperLeft);
				y += size * 6f;
				if (Play.RoleId == RoleIds.Owner) Numbers(page, edge, y, inner, size);
				return;
			}
			_kit.Text(page, Job.Note, edge, y, inner, size * 2.7f, size + 1, Palette.Ink, TextAnchor.MiddleLeft, true);
			y += size * 2.9f;

			// Who knows the work sees only what is done already.
			var lines = Job.Help != Help.Alone ? steps.Count : Job.At + (Play.Guided && Job.Step != null ? 1 : 0);
			var skill = Job.Skill != null && Job.Help != Help.Alone;
			var bottom = (skill || Play.RoleId == RoleIds.Client ? size * 2f : 8f) + (phone ? 14f : 0f);
			var line = Mathf.Min(size * 1.6f, (height - y - bottom) / Mathf.Max(1, lines));
			for (var i = 0; i < lines; i++)
			{
				var done = i < Job.At;
				var now = i == Job.At;
				var top = y + i * line;
				if (now) _kit.Card("Now", page, 10, top, width - 20, line, CrmLook.Pale);
				var dot = UiBuilder.Box("Dot", page, Vector2.up, Vector2.up, done ? Palette.Good : now ? CrmLook.Primary : CrmLook.Border);
				dot.GetComponent<Image>().sprite = UiShapes.Circle(done || now);
				var round = Mathf.Min(20f, line - 8f);
				UiKit.Place(dot, edge, top + (line - round) / 2f, round, round);
				_kit.Text(page, steps[i].Text, edge + 32, top, inner - 32, line, size - 1, now ? CrmLook.PrimaryDark : Palette.Muted, TextAnchor.MiddleLeft, now, false);
			}
			if (Play.RoleId == RoleIds.Client)
			{
				var place = _kit.Text(page, "", edge, height - bottom, inner, size * 1.5f, size - 1, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				_live.Add(() =>
				{
					var before = Business.BeforeVisitor;
					var visit = Business.Visit;
					UiBuilder.SetText(place, visit == null ? Say.It("In the queue now: {0}", Business.State.Queue) : before < 0 ? VisitTexts.Now(Business) : visit.Asked ? Say.It("It is your turn") : Say.It("Before you: {0}. You wait {1} min", before, Business.State.Tick - visit.Since));
					place.color = visit != null && !visit.Asked && before >= 0 && Business.State.Tick - visit.Since > visit.Patience * 0.6 ? Palette.Danger : Palette.Brand;
				});
			}
			else if (skill) _kit.Text(page, Say.It("{0}: learned {1} of {2}", Say.It(Job.Skill.Name), Business.Learned(Job.Skill), Job.Skill.Needed), edge, height - bottom, inner, size * 1.5f, size - 3, Palette.Good, TextAnchor.MiddleLeft, true, false);
		}

		void Numbers(RectTransform page, float x, float y, float width, int size)
		{
			var rows = new (string Name, Func<string> Value)[]
			{
				("Profit today", () => UiKit.Signed(Business.State.Today.Profit)),
				("Served", () => UiKit.Whole(Business.State.Today.Served)),
				("Rating", () => Business.State.Rating.ToString("0.0")),
				("In the queue", () => UiKit.Whole(Business.State.Queue)),
			};
			for (var i = 0; i < rows.Length; i++)
			{
				var row = rows[i];
				var half = (width - 10f) / 2f;
				var value = CrmLook.Stat(_kit, page, row.Name, x + i % 2 * (half + 10f), y + i / 2 * (size * 3.7f + 10f), half, size * 3.7f);
				_live.Add(() => UiBuilder.SetText(value, row.Value()));
			}
		}

		/// <summary>Where the next work is: an arrow, the way in metres and one line.</summary>
		void Watch(RectTransform page, float size)
		{
			var clock = _kit.Text(page, "", 0, 12, size, 34, 24, CrmLook.Border, TextAnchor.MiddleCenter, true, false);
			_live.Add(() => UiBuilder.SetText(clock, UiKit.Clock(Business.ClockHours)));
			var arrow = _arrow = UiKit.Arrow(page, 92f, Palette.Terracotta);
			arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 1f);
			arrow.anchoredPosition = new Vector2(0f, -100f);
			_far = _kit.Text(page, "", 0, 150, size, 40, 30, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			_kit.Text(page, Job.Step?.Text ?? Job.Waiting, 22, 190, size - 44, 62, 24, Palette.Cream, TextAnchor.MiddleCenter, true);
			if (Job.Steps.Count > 0) _kit.Text(page, Say.It("{0} of {1}", Job.At + 1, Job.Steps.Count), 0, 254, size, 28, 20, CrmLook.Border, TextAnchor.MiddleCenter, false, false);
		}

		// ---- Every frame ----

		public void Update()
		{
			if (_page == null) return;
			if (_alert != null && Time.time > _alertUntil) _alert = null;
			var next = _step != Job.Step;
			if (next || (Play.RoleId == RoleIds.Cashier && _padVersion != _pad.Version) || _waiting != Job.Waiting || _guided != Play.Guided || _drawnAlert != (_alert != null) || (_alert != null && _alertUntil - Time.time > 8.95f))
			{
				Draw();
				if (next && Job.Step != null && !Job.Showing) _held.Notice(5f);
				_nextLive = 0f;
			}
			if (Time.time >= _nextLive)
			{
				_nextLive = Time.time + 0.2f;
				foreach (var action in _live) action();
			}
			if (_turns && _screen != null) Turn();
			if (_hand == null) return;

			// Whoever looks for the next place keeps the hand up. The owner and a guest have nothing else to hold.
			_held.Keep = !Play.OnDevice && !Play.Paused && (Play.Guided || Catalog.IsVisitor(Play.RoleId));
			if (Play.OnDevice) _held.PutAway();
			_held.Update(Time.deltaTime);
			var low = CameraPad.IsTouch ? 312f : 24f;
			var height = _hand.sizeDelta.y;
			_hand.anchoredPosition = new Vector2(24f + _held.Shake * 7f, Mathf.Lerp(-height - 40f, low, _held.Up));
			if (_arrow != null) Point();
		}

		void Turn()
		{
			var place = _screen.transform.position;
			var to = Play.Motor.transform.position - place;
			to.y = 0f;
			if (to.sqrMagnitude < 0.04f) return;
			var angle = Mathf.Clamp(Vector3.SignedAngle(_front, to, Vector3.up), -60f, 60f);
			var before = _screen.transform.rotation;
			_screen.Put(place, place + Quaternion.Euler(0f, angle, 0f) * _front, _lean);
			_screen.transform.rotation = Quaternion.Slerp(before, _screen.transform.rotation, Time.deltaTime * 4f);
		}

		void Point()
		{
			var target = Play.NextSpot();
			_arrow.gameObject.SetActive(target != null);
			if (target == null)
			{
				UiBuilder.SetText(_far, "");
				return;
			}
			var way = new Bearing(Play.Motor.transform.position, _lens.transform.eulerAngles.y, target.transform.position);
			_arrow.localRotation = Quaternion.Euler(0f, 0f, -way.Turn);
			UiBuilder.SetText(_far, Play.Focus == target ? Say.It("Here") : Say.It("{0} m", Mathf.Max(1, Mathf.RoundToInt(way.Distance))));
		}
	}
}
