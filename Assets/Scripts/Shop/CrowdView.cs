using System;
using System.Collections.Generic;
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
				var customer = new Customer { View = Take() };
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

		public void Join()
		{
			if (People >= MostPeople) return;
			var customer = new Customer { View = Take() };
			customer.View.Place(StreetEnd(), 0f);
			_queue.Add(customer);
			var spot = _queue.Count - 1;
			customer.View.Walk(FaceTill(customer), ShopPlaces.DoorOutside, ShopPlaces.DoorInside, new Vector3(ShopPlaces.DoorInside.x, 0f, 0.2f), ShopPlaces.QueueSpot(spot));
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
				if (customer.Served) continue;
				customer.Served = true;
				customer.Sale = sale;
				return;
			}
			// More sales than people on screen: the money still shows at the till.
			OrderHanded?.Invoke(sale, ShopPlaces.Till);
		}

		/// <summary>Closing time: whoever still waits goes home; whoever has an order may still take it.</summary>
		public void SendHome()
		{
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
			var first = _queue[0];
			if (!first.Served || first.View.Moving) return;

			// Quick enough that the crowd on screen never falls behind the business.
			_nextHandOver = Time.time + 0.45f;
			_queue.RemoveAt(0);
			first.View.Cup.SetActive(true);
			OrderHanded?.Invoke(first.Sale, first.View.transform.position);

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

		PersonView Take()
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
			view.Working = false;
			view.Dress(Basis, _number++, false, Palette.Brand);
			return view;
		}

		void Return(PersonView view)
		{
			view.gameObject.SetActive(false);
			_pool.Push(view);
		}
	}
}
