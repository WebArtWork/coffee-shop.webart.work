using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Stock;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Shows the customers the business has: they come from the street, queue, take their order, sit down and leave.
	/// It only follows <see cref="Business"/>; the money is already counted when a sale gets here.
	/// </summary>
	public sealed class CrowdView : MonoBehaviour
	{
		const int MostPeople = 44;

		public PersonView PersonPrefab;
		public Material Basis;

		/// <summary>A customer took the order at this place.</summary>
		public event Action<Sale, Vector3> OrderHanded;
		/// <summary>Somebody saw the queue and turned around at this place.</summary>
		public event Action<Vector3> TurnedAway;
		/// <summary>Somebody waited too long and leaves from this place.</summary>
		public event Action<Vector3> GaveUp;

		/// <summary>A regular guest stands in the queue and says hello.</summary>
		public event Action<Regular, Vector3> Greeted;
		/// <summary>Who has this number in the queue; null for a stranger.</summary>
		public Func<long, Regular> Knows;
		/// <summary>Regulars look the same on every visit: their numbers are far from those of strangers.</summary>
		const int RegularLooks = 5000;

		/// <summary>Somebody took the order and runs without paying.</summary>
		public event Action<Sale, Vector3> RanOff;
		/// <summary>A thief has just taken something here.</summary>
		public event Action<Activity, Vector3> Stolen;

		/// <summary>A supplier put the goods down here.</summary>
		public event Action<Delivery, Vector3> Brought;

		GameObject _box;
		const float RunSpeed = 4.8f;
		float _walkSpeed;

		sealed class Customer
		{
			public PersonView View;
			public bool Served;
			public Sale Sale;
			public int Seat = -1;
			public float LeaveAt;
		}

		readonly List<Customer> _queue = new List<Customer>();
		readonly List<Customer> _inside = new List<Customer>();
		readonly Stack<PersonView> _pool = new Stack<PersonView>();
		readonly List<PersonView> _all = new List<PersonView>();
		ShopLayout _layout;
		bool[] _seatTaken = new bool[0];
		int _number;
		float _nextHandOver;
		/// <summary>The guest the player serves.</summary>
		Customer _held;

		public int People => _all.Count - _pool.Count;

		public void Use(ShopLayout layout)
		{
			_layout = layout;
			_seatTaken = new bool[layout.Seats.Length];
		}

		/// <summary>Clears the shop and fills it as the business says it is now: after loading, time away or a new interior.</summary>
		public void Rebuild(BusinessState state)
		{
			Clear();
			if (!state.Open) return;
			for (var i = 0; i < state.Queue; i++)
			{
				var customer = new Customer { View = Take(i < state.Line.Count ? Knows?.Invoke(state.Line[i].Number) : null) };
				customer.View.Place(ShopPlaces.QueueSpot(i), 90f);
				_queue.Add(customer);
			}
			for (var i = 0; i < state.SeatsBusy; i++)
			{
				var seat = FreeSeat();
				if (seat < 0) break;
				var customer = new Customer { View = Take(), Seat = seat, LeaveAt = Time.time + 4f + i * 3f };
				customer.View.Cup.SetActive(true);
				customer.View.Sit(_layout.Seats[seat]);
				_inside.Add(customer);
			}
		}

		public void Clear()
		{
			_held = null;
			DropBox();
			_queue.Clear();
			_inside.Clear();
			for (var i = 0; i < _seatTaken.Length; i++) _seatTaken[i] = false;
			_pool.Clear();
			foreach (var view in _all)
			{
				view.gameObject.SetActive(false);
				_pool.Push(view);
			}
		}

		public void Join(Regular regular = null)
		{
			if (People >= MostPeople) return;
			var customer = new Customer { View = Take(regular) };
			customer.View.Place(StreetEnd(), 0f);
			_queue.Add(customer);
			var spot = _queue.Count - 1;
			var face = FaceTill(customer);
			customer.View.Walk(regular == null ? face : () =>
			{
				face();
				Greeted?.Invoke(regular, customer.View.transform.position);
			}, ShopPlaces.DoorOutside, ShopPlaces.DoorInside, new Vector3(ShopPlaces.DoorInside.x, 0f, 0.2f), ShopPlaces.QueueSpot(spot));
		}

		public void TurnAway()
		{
			if (People >= MostPeople) return;
			var view = Take();
			view.Place(StreetEnd(), 0f);
			var end = StreetEnd();
			view.Walk(() =>
			{
				TurnedAway?.Invoke(view.transform.position);
				view.Walk(() => Return(view), ShopPlaces.DoorOutside, end);
			}, ShopPlaces.DoorOutside, ShopPlaces.DoorInside);
		}

		public void Serve(Sale sale)
		{
			foreach (var customer in _queue)
			{
				if (customer.Served || customer == _held) continue;
				customer.Served = true;
				customer.Sale = sale;
				return;
			}
			// More sales than people on screen: the money still shows at the till.
			if (sale.Unpaid) RanOff?.Invoke(sale, ShopPlaces.Till);
			else OrderHanded?.Invoke(sale, ShopPlaces.Till);
		}

		/// <summary>The first guest who still waits is the player's: the team serves the others.</summary>
		public void HoldFirst()
		{
			if (_held != null) return;
			foreach (var customer in _queue)
			{
				if (customer.Served) continue;
				_held = customer;
				return;
			}
		}

		/// <summary>The player's guest stands in the queue. True as well when the crowd on screen has nobody for the order.</summary>
		public bool HeldIsHere => _held == null || !_held.View.Moving;

		/// <summary>Where the player's guest is; null when there is none on screen.</summary>
		public Vector3? HeldPlace => _held?.View.transform.position;

		public void ReleaseHeld() => _held = null;

		public void ServeHeld(Sale sale)
		{
			var customer = _held;
			_held = null;
			if (customer == null)
			{
				Serve(sale);
				return;
			}
			customer.Served = true;
			customer.Sale = sale;
		}

		/// <summary>A guest lost patience: the player's own, or the first of the others who still waits.</summary>
		public void GiveUp(bool held)
		{
			var customer = held ? _held : _queue.Find(c => !c.Served && c != _held);
			if (held) _held = null;
			if (customer == null || !_queue.Remove(customer)) return;
			var view = customer.View;
			GaveUp?.Invoke(view.transform.position);
			if (view.transform.position.z < -4f) view.Walk(() => Return(view), StreetEnd());
			else view.Walk(() => Return(view), new Vector3(view.transform.position.x, 0f, ShopPlaces.AisleZ), new Vector3(ShopPlaces.DoorLeaving.x, 0f, ShopPlaces.AisleZ), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside, StreetEnd());
			MoveUp();
		}

		/// <summary>Walks in like a guest, takes something at this place and runs.</summary>
		public void Thief(Vector3 place, Activity what)
		{
			if (People >= MostPeople)
			{
				Stolen?.Invoke(what, place);
				return;
			}
			var view = Take();
			view.Place(StreetEnd(), 0f);
			view.Walk(() =>
			{
				Stolen?.Invoke(what, place);
				view.Speed = RunSpeed;
				Leave(view, place, new Vector3(place.x, 0f, ShopPlaces.AisleZ));
			}, ShopPlaces.DoorOutside, ShopPlaces.DoorInside, new Vector3(ShopPlaces.DoorInside.x, 0f, ShopPlaces.AisleZ), new Vector3(place.x, 0f, ShopPlaces.AisleZ), place);
		}

		/// <summary>A supplier comes in with a box, leaves it at the stock shelf and goes.</summary>
		public void Deliver(Delivery delivery)
		{
			var way = ShopPlaces.ToStock;
			var end = way[way.Length - 1];
			// One supplier on the screen is enough: the goods of the others are there already.
			if (People >= MostPeople || _box != null)
			{
				Brought?.Invoke(delivery, end);
				return;
			}
			var view = Take();
			view.Place(StreetEnd(), 0f);
			view.Carrying = true;
			_box = GameObject.CreatePrimitive(PrimitiveType.Cube);
			_box.name = "DeliveryBox";
			Destroy(_box.GetComponent<Collider>());
			_box.GetComponent<Renderer>().sharedMaterial = Palette.Paint(Basis, Palette.Line);
			_box.transform.SetParent(view.Body, false);
			_box.transform.localPosition = new Vector3(0f, 1.0f, 0.42f);
			_box.transform.localScale = new Vector3(0.5f, 0.36f, 0.38f);
			view.Walk(() =>
			{
				view.Carrying = false;
				DropBox();
				Brought?.Invoke(delivery, end);
				view.Walk(() => Return(view), way[2], way[1], new Vector3(ShopPlaces.DoorLeaving.x, 0f, ShopPlaces.AisleZ), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside, StreetEnd());
			}, ShopPlaces.DoorOutside, ShopPlaces.DoorInside, way[0], way[1], way[2], way[3]);
		}

		void DropBox()
		{
			if (_box != null) Destroy(_box);
			_box = null;
		}

		/// <summary>Closing time: whoever still waits goes home; whoever has an order may still take it.</summary>
		public void SendHome()
		{
			_held = null;
			for (var i = _queue.Count - 1; i >= 0; i--)
			{
				if (_queue[i].Served) continue;
				var view = _queue[i].View;
				_queue.RemoveAt(i);
				view.Walk(() => Return(view), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside, StreetEnd());
			}
			foreach (var customer in _inside) customer.LeaveAt = Mathf.Min(customer.LeaveAt, Time.time + 1f + _inside.Count * 0.15f);
		}

		void Update()
		{
			HandOver();
			for (var i = _inside.Count - 1; i >= 0; i--)
			{
				var customer = _inside[i];
				if (Time.time < customer.LeaveAt || customer.View.Moving) continue;
				_inside.RemoveAt(i);
				var seat = _layout.Seats[customer.Seat];
				_seatTaken[customer.Seat] = false;
				customer.View.Cup.SetActive(false);
				var side = Approach(seat);
				Leave(customer.View, side, new Vector3(side.x, 0f, ShopPlaces.AisleZ));
			}
		}

		void HandOver()
		{
			if (_queue.Count == 0 || Time.time < _nextHandOver) return;
			var at = _queue.FindIndex(c => c.Served && !c.View.Moving);
			// Somebody the team served may pass the guest who waits for the player, but nobody else.
			if (at < 0 || (at > 0 && _queue[0] != _held)) return;
			var first = _queue[at];

			// Quick enough that the crowd on screen never falls behind the business.
			_nextHandOver = Time.time + 0.45f;
			_queue.RemoveAt(at);
			first.View.Cup.SetActive(true);
			if (first.Sale.Unpaid)
			{
				RanOff?.Invoke(first.Sale, first.View.transform.position);
				first.View.Speed = RunSpeed;
			}
			else OrderHanded?.Invoke(first.Sale, first.View.transform.position);

			var away = ShopPlaces.Till + new Vector3(0.75f, 0f, -0.45f);
			var aisle = new Vector3(ShopPlaces.Till.x + 0.75f, 0f, ShopPlaces.AisleZ);
			var seat = first.Sale.StaysInside ? FreeSeat() : -1;
			if (seat >= 0)
			{
				first.Seat = seat;
				first.LeaveAt = float.MaxValue;
				_inside.Add(first);
				var place = _layout.Seats[seat];
				var side = Approach(place);
				first.View.Walk(() =>
				{
					first.View.Sit(place);
					first.LeaveAt = Time.time + 26f + _number % 5 * 3f;
				}, away, aisle, new Vector3(side.x, 0f, ShopPlaces.AisleZ), side);
			}
			else
			{
				Leave(first.View, away, aisle);
			}

			MoveUp();
		}

		void MoveUp()
		{
			for (var i = 0; i < _queue.Count; i++)
			{
				var customer = _queue[i];
				// People still on their way in find their place when they get there.
				if (customer.View.transform.position.z < -4f) customer.View.Walk(FaceTill(customer), ShopPlaces.DoorOutside, ShopPlaces.DoorInside, new Vector3(ShopPlaces.DoorInside.x, 0f, 0.2f), ShopPlaces.QueueSpot(i));
				else customer.View.Walk(FaceTill(customer), ShopPlaces.QueueSpot(i));
			}
		}

		static Action FaceTill(Customer customer) => () => customer.View.Face(customer.View.transform.position.x > ShopPlaces.Till.x - 0.1f ? 0f : 90f);

		void Leave(PersonView view, Vector3 first, Vector3 second)
		{
			view.Walk(() => Return(view), first, second, new Vector3(ShopPlaces.DoorLeaving.x, 0f, ShopPlaces.AisleZ), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside, StreetEnd());
		}

		/// <summary>The free spot behind a chair, on the side away from its table.</summary>
		static Vector3 Approach(Transform seat)
		{
			var spot = seat.position - seat.forward * 0.5f;
			spot.y = 0f;
			return spot;
		}

		int FreeSeat()
		{
			// Start somewhere else each time, so people do not fill the tables in order.
			for (var i = 0; i < _seatTaken.Length; i++)
			{
				var seat = (i + _number * 5) % _seatTaken.Length;
				if (_seatTaken[seat]) continue;
				_seatTaken[seat] = true;
				return seat;
			}
			return -1;
		}

		Vector3 StreetEnd() => _number % 2 == 0 ? ShopPlaces.StreetLeft : ShopPlaces.StreetRight;

		PersonView Take(Regular regular = null)
		{
			PersonView view;
			if (_pool.Count > 0)
			{
				view = _pool.Pop();
				view.gameObject.SetActive(true);
			}
			else
			{
				view = Instantiate(PersonPrefab, transform);
				_all.Add(view);
			}
			if (_walkSpeed <= 0f) _walkSpeed = view.Speed;
			view.Speed = _walkSpeed;
			view.Working = false;
			view.Carrying = false;
			view.Dress(Basis, regular != null ? RegularLooks + regular.Id * 11 : _number++, false, Palette.Brand);
			return view;
		}

		void Return(PersonView view)
		{
			view.gameObject.SetActive(false);
			_pool.Push(view);
		}
	}
}
