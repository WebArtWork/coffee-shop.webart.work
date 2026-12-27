namespace ITKamianets.Engine.Work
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
		/// <summary>Goes into saves: never rename.</summary>
		public string Id;
		public string RoleId;
		/// <summary>English, the key of the translation.</summary>
		public string Name;
		/// <summary>Good tasks until nobody has to help any more.</summary>
		public int Needed;

		/// <summary>The first third is told, then only checked.</summary>
		public Help HelpAfter(int learned) => learned >= Needed ? Help.Alone : learned * 3 < Needed ? Help.Tell : Help.Check;
	}
}
