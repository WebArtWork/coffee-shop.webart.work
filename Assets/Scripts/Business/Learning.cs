using System;
using System.Collections.Generic;
using System.Linq;

namespace WebArtWork.CoffeeShop
{
	/// <summary>How much a colleague helps with the task now. It gets less with every good task of the same kind.</summary>
	public enum Help
	{
		/// <summary>Says what to do at every step, and how.</summary>
		Tell,
		/// <summary>Watches; speaks only after a mistake or when the player stands still.</summary>
		Check,
		/// <summary>The player knows it by heart.</summary>
		Alone,
	}

	/// <summary>Something to learn in a role, for example a latte.</summary>
	public sealed class Skill
	{
		public string Id;
		public string RoleId;
		/// <summary>English, the key of the translation.</summary>
		public string Name;
		/// <summary>Good tasks until nobody has to help any more.</summary>
		public int Needed;
	}

	/// <summary>What there is to learn. The player learns each drink and each dessert by itself, as people do.</summary>
	public static class Learning
	{
		/// <summary>Work at least this good teaches something.</summary>
		public const double GoodWork = 0.6;

		public static readonly IReadOnlyList<Skill> Skills = Catalog.Drinks.Select(d => Make(RoleIds.Barista, d.Name, 10))
			.Concat(new[] { Make(RoleIds.Cashier, "Card payment", 10), Make(RoleIds.Cashier, "Cash and change", 10) })
			.Append(Make(RoleIds.Manager, "Solving problems", 5))
			// One time in the oven is six desserts.
			.Concat(PastryCookJob.Desserts.Select(name => Make(RoleIds.PastryCook, name, 3)))
			.Append(Make(RoleIds.Purchasing, "Counting and ordering", 5))
			.Append(Make(RoleIds.Accountant, "Keeping the books", 5))
			.Append(Make(RoleIds.Marketing, "Photos and posts", 5))
			.Append(Make(RoleIds.Cleaner, "Safe cleaning", 5))
			.ToArray();

		static Skill Make(string role, string name, int needed) => new Skill { Id = role + "/" + name, RoleId = role, Name = name, Needed = needed };

		public static Skill Find(string role, string name) => Skills.First(s => s.RoleId == role && s.Name == name);
		public static IEnumerable<Skill> Of(string role) => Skills.Where(s => s.RoleId == role);
	}

	/// <summary>What the player has learned so far. It is saved, and hired people never lose their place because of it.</summary>
	public sealed partial class Business
	{
		public int Learned(Skill skill) => State.Learned.TryGetValue(skill.Id, out var count) ? Math.Min(count, skill.Needed) : 0;
		public bool Knows(Skill skill) => Learned(skill) >= skill.Needed;
		public bool KnowsAll(string roleId) => Learning.Of(roleId).All(Knows);

		/// <summary>0 to 1 for the whole role.</summary>
		public double LearnedPart(string roleId) => Learning.Of(roleId).Average(s => Learned(s) / (double)s.Needed);

		/// <summary>The first third is told, then only checked.</summary>
		public Help HelpWith(Skill skill)
		{
			var learned = Learned(skill);
			return learned >= skill.Needed ? Help.Alone : learned * 3 < skill.Needed ? Help.Tell : Help.Check;
		}

		/// <summary>A colleague has shown the work of this role once.</summary>
		public bool WasShown(string roleId) => State.Shown.Contains(roleId);

		public void MarkShown(string roleId)
		{
			if (!WasShown(roleId)) State.Shown.Add(roleId);
		}

		void Learn(Skill skill, WorkResult result)
		{
			result.Skill = skill;
			var before = Learned(skill);
			if (result.Quality >= Learning.GoodWork && before < skill.Needed) State.Learned[skill.Id] = before + 1;
			result.Mastered = before < skill.Needed && Knows(skill);
		}
	}
}
