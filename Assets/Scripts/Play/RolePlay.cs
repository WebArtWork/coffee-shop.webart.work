using System;
using System.Collections.Generic;
using ITKamianets.Engine.Character;
using ITKamianets.Engine.CharacterView;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.TopDown;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What the player did in one shift.</summary>
	public sealed class ShiftSummary
	{
		public string RoleId;
		public int Tasks;
		public double Quality;
		public double Money;
		public int Minutes;
		public int Desserts;
		public double Clean;
	}

	/// <summary>
	/// The player inside the shop: switches between the overhead view and first person, finds what the player looks at and
	/// passes presses to the <see cref="RoleJob"/>. Walking and looking are the Character View constructor's.
	/// </summary>
	public sealed class RolePlay : MonoBehaviour
	{
		const float LookAngle = 26f;
		const float PhotoAngle = 14f;
		const float PhotoDistance = 6.5f;
		const float NearPerson = 0.62f;

		public CoffeeShopGame Game;
		public CharacterMotor Motor;
		public CharacterViewCamera View;
		public OverheadCamera Overhead;
		public Camera Lens;
		/// <summary>Ceiling and the walls the overhead view leaves out.</summary>
		public GameObject Room;
		public GameObject Hands;
		/// <summary>In the order of <see cref="Item"/>.</summary>
		public GameObject[] Items = new GameObject[0];
		public WorkSpot[] Stains = new WorkSpot[0];
		public WorkSpot[] Guests = new WorkSpot[0];

		public RoleJob Job { get; private set; }
		public string RoleId { get; private set; }
		public bool Playing => Job != null;
		/// <summary>The place that is worked at when the player presses now; null when nothing is close enough.</summary>
		public WorkSpot Focus { get; private set; }
		/// <summary>A menu is open over the shift.</summary>
		public bool Paused { get; set; }

		public event Action Started;
		public event Action<ShiftSummary> Ended;
		public event Action<WorkResult> TaskFinished;

		readonly List<WorkSpot> _spots = new List<WorkSpot>();
		ShiftSummary _summary;
		PersonView _visitor;
		int _visitorLook = 31;
		float _overheadView, _overheadNear;
		float _nextSound;
		bool _pressed, _held;

		/// <summary>Called by the game after the business accepted the shift.</summary>
		public void Begin(string roleId, ShopLayout layout)
		{
			RoleId = roleId;
			_summary = new ShiftSummary { RoleId = roleId };
			Job = Jobs.Create(roleId, Game.Business, unchecked((int)Game.Business.State.Tick * 397 ^ (int)Game.Business.State.CustomerNumber));
			if (Job is GuestJob guests) guests.GuestIsHere = () => Game.Crowd.HeldIsHere;
			Job.StepDone += OnStepDone;
			Job.Finished += OnFinished;
			_spots.Clear();
			_spots.AddRange(layout.Spots);
			_spots.AddRange(Stains);
			_spots.AddRange(Guests);

			_overheadView = Lens.fieldOfView;
			_overheadNear = Lens.nearClipPlane;
			Overhead.enabled = false;
			Lens.nearClipPlane = 0.05f;
			Room.SetActive(true);
			Hands.SetActive(true);
			Motor.gameObject.SetActive(true);
			var start = ShopPlaces.Start(roleId);
			Motor.Teleport(start, 180f);
			View.Target = Motor;
			View.enabled = true;
			View.SetLook(180f, 12f);
			Paused = false;
			Started?.Invoke();
			Show();
		}

		public void End()
		{
			if (!Playing) return;
			var summary = _summary;
			summary.Tasks = Job.Done;
			summary.Quality = Job.AverageQuality;
			Job = null;
			RoleId = null;
			Focus = null;
			Paused = false;
			Game.Business.EndShift();
			Game.Crowd.ReleaseHeld();

			View.enabled = false;
			Motor.gameObject.SetActive(false);
			Room.SetActive(false);
			Hands.SetActive(false);
			foreach (var stain in Stains) stain.gameObject.SetActive(false);
			if (_visitor != null) _visitor.gameObject.SetActive(false);
			foreach (var person in PersonView.All) person.Hide(false);
			ShowStock(PurchasingJob.MostOnShelf, PurchasingJob.MostOnShelf, PurchasingJob.MostOnShelf);
			EngineInput.Default.PlayerEnabled = true;
			Lens.fieldOfView = _overheadView;
			Lens.nearClipPlane = _overheadNear;
			Overhead.enabled = true;
			Overhead.Snap();
			Ended?.Invoke(summary);
		}

		// ---- The hands of the player ----

		/// <summary>One press on what the player looks at, or stops the running needle.</summary>
		public void Act()
		{
			if (!Playing) return;
			if (Job.Running)
			{
				Job.Press(Job.Step.Spot);
				return;
			}
			if (Focus == null || Job.Step == null) return;
			var step = Job.Step;
			Job.Press(Focus.Id, step.Kind == StepKind.Photo ? PhotoAim(Focus) : 1);
			if (step.Kind == StepKind.Timing) Game.Sounds.Play(step.Sound);
			else if (step.Kind == StepKind.Recipe) Game.Sounds.Play(ShopSound.Click);
		}

		/// <summary>Keeps the button down for this frame; the real buttons do the same.</summary>
		public void HoldNow() => _held = true;

		/// <summary>Puts the player in front of a place, looking at it.</summary>
		public void GoTo(WorkSpot spot, bool photo = false)
		{
			var stand = photo ? new Vector3(spot.transform.position.x, 0f, Mathf.Min(spot.transform.position.z - 2.2f, 0.9f)) : spot.Stand;
			Motor.Teleport(stand, 0f);
			var to = spot.transform.position - (stand + Vector3.up * Motor.Settings.StandingEyeHeight);
			var turn = Quaternion.LookRotation(to).eulerAngles;
			View.SetLook(turn.y, Mathf.DeltaAngle(0f, turn.x));
		}

		/// <summary>The places of the step to do now (several only for a recipe).</summary>
		public IEnumerable<WorkSpot> Targets()
		{
			if (!Playing || Job.Step == null) yield break;
			foreach (var spot in _spots)
				if (Job.Uses(spot.Id, spot.Index)) yield return spot;
		}

		void Update()
		{
			if (!Playing) return;
			if (Game.Business.MyOrder != null) Game.Crowd.HoldFirst();
			if (!Paused) Job.Update(Time.deltaTime);

			var input = EngineInput.Default;
			var walking = !Paused && !Job.Asking;
			if (input.PlayerEnabled != walking) input.PlayerEnabled = walking;
			else if (walking)
			{
				_pressed = input.Player.Interact.WasPressedThisFrame() || input.Player.Primary.WasPressedThisFrame();
				_held |= input.Player.Interact.IsPressed() || input.Player.Primary.IsPressed();
			}
			Focus = walking ? Find() : null;
			if (_pressed) Act();
			if (Playing && _held && Focus != null && Job.Step?.Kind == StepKind.Hold)
			{
				if (Time.time >= _nextSound)
				{
					_nextSound = Time.time + 0.45f;
					Game.Sounds.Play(ShopSound.Scrub);
				}
				Job.Hold(Time.deltaTime);
			}
			_pressed = _held = false;
			Show();
		}

		WorkSpot Find()
		{
			WorkSpot best = null;
			var photo = Job.Step?.Kind == StepKind.Photo;
			var closest = photo ? PhotoAngle : LookAngle;
			var eye = Lens.transform.position;
			foreach (var spot in Targets())
			{
				var to = spot.transform.position - eye;
				if (photo ? to.magnitude > PhotoDistance : Flat(spot.Stand - Motor.transform.position) > spot.Reach) continue;
				var angle = Vector3.Angle(Lens.transform.forward, to);
				if (angle >= closest) continue;
				closest = angle;
				best = spot;
			}
			return best;
		}

		double PhotoAim(WorkSpot spot)
		{
			var to = spot.transform.position - Lens.transform.position;
			var centred = 1f - Mathf.Clamp01((Vector3.Angle(Lens.transform.forward, to) - 3f) / 14f);
			// Too close cuts the subject off, too far makes it tiny.
			var distance = to.magnitude;
			var framed = distance < 1.2f ? 0.5f : distance > 4.5f ? 0.7f : 1f;
			return centred * framed;
		}

		static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;

		void OnStepDone(JobStep step)
		{
			if (step.Kind != StepKind.Timing && step.Kind != StepKind.Hold) Game.Sounds.Play(step.Sound);
		}

		void OnFinished(WorkResult result)
		{
			_summary.Money += (result.Sale?.Amount ?? 0) + result.Tip;
			_summary.Minutes += result.Minutes;
			_summary.Desserts += result.Desserts;
			_summary.Clean += result.Clean;
			if (result.Sale != null) Game.Crowd.ServeHeld(result.Sale.Value);
			else Game.Sounds.Play(ShopSound.Good);
			TaskFinished?.Invoke(result);
		}

		// ---- What the task needs in the scene ----

		void Show()
		{
			var hand = Job.Step?.Hand ?? Item.None;
			for (var i = 0; i < Items.Length; i++)
				if (Items[i] != null && Items[i].activeSelf != (i == (int)hand)) Items[i].SetActive(i == (int)hand);

			foreach (var stain in Stains) Switch(stain.gameObject, Waits(Spot.Stain, stain.Index));
			WorkSpot place = null;
			foreach (var guest in Guests)
				if (Waits(Spot.Guest, guest.Index)) place = guest;
			ShowVisitor(place);
			if (Job is PurchasingJob stock) ShowStock(stock.Beans, stock.Milk, stock.Cups);

			// Nobody is walked through with open eyes.
			var eye = Motor.transform.position;
			foreach (var person in PersonView.All) person.Hide(Flat(person.transform.position - eye) < NearPerson);
		}

		static void Switch(GameObject target, bool on)
		{
			if (target.activeSelf != on) target.SetActive(on);
		}

		bool Waits(Spot spot, int index)
		{
			for (var i = Job.At; i < Job.Steps.Count; i++)
				if (Job.Steps[i].Spot == spot && Job.Steps[i].Index == index) return true;
			return false;
		}

		void ShowVisitor(WorkSpot place)
		{
			if (place == null)
			{
				if (_visitor != null) Switch(_visitor.gameObject, false);
				return;
			}
			if (_visitor == null) _visitor = Instantiate(Game.Crowd.PersonPrefab, transform);
			var at = place.transform.position;
			at.y = 0f;
			if (!_visitor.gameObject.activeSelf || Flat(_visitor.transform.position - at) > 0.1f)
			{
				_visitor.gameObject.SetActive(true);
				_visitor.Dress(Game.Crowd.Basis, _visitorLook += 5, false, Palette.Brand);
				_visitor.Place(at, 180f);
			}
			var to = Motor.transform.position - at;
			_visitor.Face(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
		}

		void ShowStock(int beans, int milk, int cups)
		{
			var layout = Game.Layout;
			if (layout == null) return;
			ShowSome(layout.Beans, beans);
			ShowSome(layout.Milk, milk);
			ShowSome(layout.CupStock, cups);
		}

		static void ShowSome(GameObject[] things, int count)
		{
			for (var i = 0; i < things.Length; i++) Switch(things[i], i < count);
		}
	}
}
