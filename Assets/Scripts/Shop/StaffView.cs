using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Puts the owner and everybody hired at their places. The owner covers the till or the machine while nobody is hired for it.</summary>
	public sealed class StaffView : MonoBehaviour
	{
		public PersonView PersonPrefab;
		public Material Basis;

		public readonly struct Tag
		{
			public readonly Transform Who;
			public readonly string Text;
			/// <summary>Something is wrong with this person.</summary>
			public readonly bool Alert;
			public Tag(Transform who, string text, bool alert = false) { Who = who; Text = text; Alert = alert; }
		}

		/// <summary>Who is in the shop and what to write above them.</summary>
		public IReadOnlyList<Tag> Tags => _tags;

		readonly Dictionary<string, PersonView> _people = new Dictionary<string, PersonView>();
		readonly List<Tag> _tags = new List<Tag>();
		readonly HashSet<string> _seen = new HashSet<string>();
		PersonView _cleaner;
		int _cleanerStop;
		float _cleanerNext;
		bool _open;
		bool _cleanerIdle;

		static readonly Vector3[] CleanerStops =
		{
			new Vector3(-0.6f, 0f, ShopPlaces.AisleZ), new Vector3(1.85f, 0f, ShopPlaces.AisleZ), new Vector3(1.85f, 0f, -2.3f),
			new Vector3(1.85f, 0f, ShopPlaces.AisleZ), new Vector3(4.35f, 0f, ShopPlaces.AisleZ), new Vector3(4.35f, 0f, -2.3f),
			new Vector3(4.35f, 0f, ShopPlaces.AisleZ), new Vector3(-3.2f, 0f, ShopPlaces.AisleZ), new Vector3(-3.2f, 0f, -3.4f),
			new Vector3(-3.2f, 0f, ShopPlaces.AisleZ),
		};

		public void Refresh(Business business, ShopLayout layout)
		{
			_tags.Clear();
			_seen.Clear();
			_open = business.State.Open;

			var next = new Dictionary<string, int>();
			foreach (var employee in business.State.Team)
			{
				// The others have a free shift or are ill.
				if (!business.IsHere(employee) || employee.Contract == Contract.Outsourced) continue;
				next.TryGetValue(employee.RoleId, out var index);
				next[employee.RoleId] = index + 1;
				var view = Person(employee.Id, Look(employee), Palette.Brand);
				var idle = business.IsIdle(employee);
				Put(view, employee.RoleId, index);
				if (idle) view.Working = false;
				view.Texting = idle;
				view.Tired = Business.LooksTired(employee);
				if (_cleaner == view) _cleanerIdle = idle;
				// The player took this person's place; a new player has them as the Mentor.
				var replaced = employee.RoleId == business.ShiftRole && index == 0;
				view.gameObject.SetActive(!replaced);
				if (replaced) continue;
				_tags.Add(new Tag(view.transform, idle ? Say.It("{0}: on the phone", Say.It(employee.Name)) : Say.It(Catalog.Role(employee.RoleId).Name), idle));
			}

			if (business.CanOpen && business.ShiftRole == null)
			{
				var owner = Person("owner", 2, Palette.Terracotta);
				var noCashier = business.Here(RoleIds.Cashier) == 0;
				var noBarista = business.Here(RoleIds.Barista) == 0;
				if (noCashier) Stand(owner, ShopPlaces.Cashiers[0], 180f, true);
				else if (noBarista) Stand(owner, ShopPlaces.Baristas[0], 180f, true);
				else Stand(owner, ShopPlaces.OwnerFree, 60f, false);
				_tags.Add(new Tag(owner.transform, Say.It("You")));
			}

			foreach (var pair in new List<KeyValuePair<string, PersonView>>(_people))
			{
				if (_seen.Contains(pair.Key)) continue;
				if (pair.Value == _cleaner) _cleaner = null;
				Destroy(pair.Value.gameObject);
				_people.Remove(pair.Key);
			}

			var desks = new[] { RoleIds.Accountant, RoleIds.Marketing, RoleIds.Purchasing };
			for (var i = 0; i < layout.Desks.Length; i++) layout.Desks[i].SetActive(business.Count(desks[i]) > 0 || business.ShiftRole == desks[i]);
		}

		/// <summary>The same person looks the same everywhere.</summary>
		public static int Look(Employee employee) => employee.Name.Length * 5 + (int)(employee.Skill * 100);

		PersonView Person(string id, int look, Color apron)
		{
			_seen.Add(id);
			if (_people.TryGetValue(id, out var view)) return view;
			view = Instantiate(PersonPrefab, transform);
			view.Dress(Basis, look, true, apron);
			_people[id] = view;
			return view;
		}

		void Put(PersonView view, string role, int index)
		{
			switch (role)
			{
				case RoleIds.Barista: Stand(view, ShopPlaces.Baristas[index % ShopPlaces.Baristas.Length], 180f, true); break;
				case RoleIds.Cashier: Stand(view, ShopPlaces.Cashiers[index % ShopPlaces.Cashiers.Length], 180f, true); break;
				case RoleIds.PastryCook: Stand(view, ShopPlaces.PastryCook, 180f, true); break;
				case RoleIds.Manager: Stand(view, ShopPlaces.Manager, 235f, false); break;
				case RoleIds.Accountant: Stand(view, ShopPlaces.Desks[0], 180f, true); break;
				case RoleIds.Marketing: Stand(view, ShopPlaces.Desks[1], 180f, true); break;
				case RoleIds.Purchasing: Stand(view, ShopPlaces.Desks[2], 180f, true); break;
				case RoleIds.Cleaner:
					if (_cleaner == view) break;
					_cleaner = view;
					view.Speed = 1.1f;
					view.Place(CleanerStops[0], 180f);
					break;
			}
		}

		void Stand(PersonView view, Vector3 place, float yaw, bool works)
		{
			view.Place(place, yaw);
			view.Working = works && _open;
		}

		void Update()
		{
			if (_cleaner == null || _cleanerIdle || !_cleaner.gameObject.activeSelf || !_open || _cleaner.Moving || Time.time < _cleanerNext) return;
			_cleanerStop = (_cleanerStop + 1) % CleanerStops.Length;
			_cleaner.Working = false;
			var cleaner = _cleaner;
			cleaner.Walk(() =>
			{
				cleaner.Working = true;
				_cleanerNext = Time.time + 2.5f;
			}, CleanerStops[_cleanerStop]);
		}
	}
}
