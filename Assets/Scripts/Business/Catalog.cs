using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of the roles. They go into the save: never rename them.</summary>
	public static class RoleIds
	{
		public const string Barista = "barista";
		public const string Cashier = "cashier";
		public const string Manager = "manager";
		public const string PastryCook = "pastry-cook";
		public const string Purchasing = "purchasing-manager";
		public const string Accountant = "accountant";
		public const string Marketing = "marketing-specialist";
		public const string Cleaner = "cleaner";
	}

	/// <summary>Stable ids of the software. They go into the save: never rename them.</summary>
	public static class SoftwareIds
	{
		public const string Pos = "pos";
		public const string Stock = "stock";
		public const string Accounting = "accounting";
		public const string Shifts = "shifts";
		public const string Loyalty = "loyalty";
		public const string OnlineOrders = "online-orders";
	}

	/// <summary>Stable ids of the interiors. They go into the save: never rename them.</summary>
	public static class InteriorIds
	{
		public const string Cozy = "cozy-corner";
		public const string Loft = "city-loft";
		public const string Garden = "green-garden";
	}

	public sealed class Role
	{
		public string Id;
		public string Name;
		public string Duty;
		public string Effect;
		/// <summary>The EduDB subjects this role learns from.</summary>
		public string Subjects;
		public int Limit;
		public int DayWage;
		/// <summary>Needed from the first day; until somebody is hired the owner does this work.</summary>
		public bool FirstDay;
	}

	public sealed class Software
	{
		public string Id;
		public string Name;
		public string Does;
		public string Effect;
		public int Price;
		public int DayFee;
		public bool Required;
	}

	public sealed class Interior
	{
		public string Id;
		public string Name;
		public string Look;
		public int Price;
		public int Seats;
		/// <summary>How much more people walk in because of how it looks (1 = no change).</summary>
		public double Appeal;
		/// <summary>0 to 1: how nice it is to sit here. Part of the rating.</summary>
		public double Comfort;
	}

	public sealed class Drink
	{
		public string Name;
		public int Price;
		public int Cost;
	}

	/// <summary>
	/// Everything that can be hired, bought or sold. The roles and their descriptions come from the coffee shop page of
	/// EduDB (https://edudb.webart.work/business/coffee-shop). The software list is a static placeholder until the real
	/// list is ready: only this file has to change. Money is in hryvnias.
	/// </summary>
	public static class Catalog
	{
		public const double StartingCash = 60000;
		public const double DayRent = 1800;

		public static readonly IReadOnlyList<Role> Roles = new[]
		{
			new Role { Id = RoleIds.Barista, Name = "Barista", FirstDay = true, Limit = 3, DayWage = 1100, Duty = "Makes coffee and other drinks, and sets the grind, the water and the milk.", Effect = "About 11 drinks an hour each, and better coffee.", Subjects = "Cooking, Chemistry, English language" },
			new Role { Id = RoleIds.Cashier, Name = "Cashier", FirstDay = true, Limit = 2, DayWage = 900, Duty = "Takes orders and payments, and closes the till at the end of the day.", Effect = "Takes about 22 orders an hour.", Subjects = "Maths, Ukrainian language, English language" },
			new Role { Id = RoleIds.Manager, Name = "Manager", Limit = 1, DayWage = 1500, Duty = "Plans shifts, trains new people and solves problems of guests.", Effect = "A team of 5 or more works 30% slower without one.", Subjects = "Business, Maths, Ukrainian language" },
			new Role { Id = RoleIds.PastryCook, Name = "Pastry cook", Limit = 1, DayWage = 1300, Duty = "Makes desserts, sandwiches and pastries for the display.", Effect = "Desserts cost less to make and sell almost twice as often.", Subjects = "Cooking, Chemistry, Maths" },
			new Role { Id = RoleIds.Purchasing, Name = "Purchasing manager", Limit = 1, DayWage = 1000, Duty = "Orders beans, milk and cups, and watches stock and expiry dates.", Effect = "Ingredients cost about 15% less.", Subjects = "Maths, Business" },
			new Role { Id = RoleIds.Accountant, Name = "Accountant", Limit = 1, DayWage = 700, Duty = "Keeps the records, pays taxes and salaries, and files reports on time.", Effect = "Fines for late reports drop by 2.5% of sales.", Subjects = "Maths, Business, Informatics" },
			new Role { Id = RoleIds.Marketing, Name = "Marketing specialist", Limit = 1, DayWage = 1100, Duty = "Runs social networks and advertising, and finds out what brings customers.", Effect = "About 35% more people walk in.", Subjects = "Business, Ukrainian language, Informatics" },
			new Role { Id = RoleIds.Cleaner, Name = "Cleaner", Limit = 1, DayWage = 600, Duty = "Keeps the rooms clean and uses cleaning products safely.", Effect = "Keeps the shop clean when it gets busy.", Subjects = "Chemistry, Biology" },
		};

		public static readonly IReadOnlyList<Software> SoftwareList = new[]
		{
			new Software { Id = SoftwareIds.Pos, Name = "Till system (POS)", Price = 6000, DayFee = 60, Required = true, Does = "Orders and payments. Records who did not pay.", Effect = "Required to open the shop." },
			new Software { Id = SoftwareIds.Stock, Name = "Stock control", Price = 4500, DayFee = 70, Does = "Counts the stock. Records theft and spoiled milk.", Effect = "7% less spent on ingredients." },
			new Software { Id = SoftwareIds.Accounting, Name = "Accounting", Price = 5000, DayFee = 80, Does = "Taxes and salaries. Records missing and fake money.", Effect = "Fines for mistakes drop by 1.5% of sales." },
			new Software { Id = SoftwareIds.Shifts, Name = "Shift planner", Price = 3500, DayFee = 50, Does = "Who works when. Records who comes late.", Effect = "5% less paid in wages (no overtime)." },
			new Software { Id = SoftwareIds.Loyalty, Name = "Loyalty cards", Price = 7000, DayFee = 120, Does = "Every tenth coffee free. Records misused cards.", Effect = "10% more customers." },
			new Software { Id = SoftwareIds.OnlineOrders, Name = "Online orders", Price = 9000, DayFee = 180, Does = "Order from the phone. Records orders left behind.", Effect = "15% more customers." },
		};

		public static readonly IReadOnlyList<Interior> Interiors = new[]
		{
			new Interior { Id = InteriorIds.Cozy, Name = "Cozy Corner", Price = 24000, Seats = 10, Appeal = 1.00, Comfort = 0.55, Look = "Oak floor, cream walls, round tables and warm lamps." },
			new Interior { Id = InteriorIds.Loft, Name = "City Loft", Price = 42000, Seats = 12, Appeal = 1.15, Comfort = 0.75, Look = "Brick wall, dark steel, square tables and big pendants." },
			new Interior { Id = InteriorIds.Garden, Name = "Green Garden", Price = 65000, Seats = 16, Appeal = 1.35, Comfort = 1.00, Look = "Light terrazzo, sage walls and plants everywhere." },
		};

		public static readonly IReadOnlyList<Drink> Drinks = new[]
		{
			new Drink { Name = "Espresso", Price = 60, Cost = 14 },
			new Drink { Name = "Americano", Price = 65, Cost = 15 },
			new Drink { Name = "Cappuccino", Price = 85, Cost = 24 },
			new Drink { Name = "Latte", Price = 95, Cost = 28 },
			new Drink { Name = "Flat white", Price = 100, Cost = 30 },
			new Drink { Name = "Tea", Price = 55, Cost = 9 },
		};

		public const int DessertPrice = 110;
		public const int DessertBoughtCost = 65;
		public const int DessertHomeCost = 38;

		public static readonly string[] PriceNames = { "Low", "Normal", "High" };
		public static readonly double[] PriceFactors = { 0.88, 1.0, 1.15 };
		public static readonly double[] PriceDemand = { 1.18, 1.0, 0.80 };

		public static readonly string[] FirstNames =
		{
			"Olena", "Andrii", "Iryna", "Taras", "Sofiia", "Maksym", "Nadiia", "Bohdan", "Yuliia", "Denys", "Kateryna", "Ostap",
			"Mariia", "Roman", "Daryna", "Ihor", "Oksana", "Nazar", "Solomiia", "Petro", "Vira", "Artem", "Zlata", "Yurii",
		};

		public static Role Role(string id) => Find(Roles, r => r.Id == id);
		public static Software Software(string id) => Find(SoftwareList, s => s.Id == id);
		public static Interior Interior(string id) => Find(Interiors, i => i.Id == id);

		static T Find<T>(IReadOnlyList<T> list, System.Func<T, bool> match) where T : class
		{
			for (var i = 0; i < list.Count; i++)
				if (match(list[i])) return list[i];
			return null;
		}
	}
}
