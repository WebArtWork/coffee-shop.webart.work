using System;

namespace WebArtWork.CoffeeShop
{
	/// <summary>An interior made in VRoom, as the rules see it. The room itself is loaded by its project id.</summary>
	public sealed class RoomInterior : Interior
	{
		/// <summary>The id of an interior from VRoom begins with this; the rest is the project id.</summary>
		public const string Prefix = "vroom:";

		/// <summary>What the project had when it was read.</summary>
		public long Revision;
		public int Decor;
		public bool HasTill, HasMachine, HasStock, HasWorktop;
		/// <summary>Desks that somebody can work at.</summary>
		public int Desks;

		public static string IdOf(string project) => Prefix + project;
		public static string ProjectOf(string interiorId) => interiorId != null && interiorId.StartsWith(Prefix, StringComparison.Ordinal) ? interiorId.Substring(Prefix.Length) : null;

		/// <summary>Works out price, appeal and comfort from what is in the room, on the scale of the interiors of the game.</summary>
		public void Rate(double area)
		{
			Price = 9000 + 1800 * Seats;
			Appeal = Math.Round(Math.Max(0.85, Math.Min(1.35, 0.9 + 0.02 * Seats + 0.01 * Decor)), 2);
			// Nobody likes to sit back to back, and an empty hall is not cosy either.
			var space = Seats == 0 ? 0 : Math.Min(1, area / Seats / 6);
			Comfort = Math.Round(Math.Min(1, 0.55 * space + 0.05 * Decor), 2);
		}
	}

	public sealed partial class Business
	{
		public const string NothingToSellAt = "This interior has no place to sell coffee, so there was no income. On day {0} the money ran out and the shop closed.";

		/// <summary>Asked for in every step: it allocates nothing.</summary>
		public Interior InteriorOf(string id)
		{
			foreach (var room in State.Rooms)
				if (room.Id == id) return room;
			return Catalog.Interior(id);
		}

		/// <summary>The interior from VRoom the shop is in; null for the interiors of the game.</summary>
		public RoomInterior CurrentRoom => CurrentInterior as RoomInterior;

		/// <summary>There is a till to pay at and a machine to make coffee with. The shop may open without them, but it earns nothing.</summary>
		public bool CanSell => !(CurrentInterior is RoomInterior room) || (room.HasTill && room.HasMachine);

		/// <summary>Remembers a room that was read from VRoom, new or changed. What is neither bought nor new is forgotten.</summary>
		public void PutRoom(RoomInterior room)
		{
			var at = State.Rooms.FindIndex(known => known.Id == room.Id);
			if (at >= 0) State.Rooms[at] = room;
			else State.Rooms.Add(room);
			State.Rooms.RemoveAll(known => known != room && known.Id != State.InteriorId && !State.OwnedInteriors.Contains(known.Id));
			if (State.InteriorId != room.Id) return;
			State.SeatsBusy = Math.Min(State.SeatsBusy, Seats);
			_ratesReady = false;
		}

		string WhatIsMissingFor(string roleId)
		{
			var room = CurrentRoom;
			if (room == null) return null;
			switch (roleId)
			{
				case RoleIds.Barista: return room.HasMachine ? null : "This interior has no coffee machine";
				case RoleIds.Cashier: return room.HasTill ? null : "This interior has no till";
				case RoleIds.PastryCook: return room.HasWorktop ? null : "This interior has no worktop";
				case RoleIds.Purchasing: return room.HasStock ? null : "This interior has no stock shelf";
				case RoleIds.Accountant:
				case RoleIds.Marketing: return room.Desks > 0 ? null : "This interior has no desk";
				default: return null;
			}
		}
	}
}
