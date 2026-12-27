namespace ITKamianets.Engine.Service
{
	/// <summary>Knows whether somebody at work does anything. Tick it with the time of the business and call Active for every piece of work.</summary>
	public sealed class Attention
	{
		/// <summary>So many ticks without work are normal: walking, reading, thinking.</summary>
		public readonly int Grace;

		public Attention(int grace)
		{
			Grace = grace;
		}

		/// <summary>Ticks since the last piece of work.</summary>
		public int Still { get; private set; }
		public bool Idle => Still > Grace;

		public void Active() => Still = 0;
		public void Tick() => Still++;

		/// <summary>True once every <paramref name="every"/> ticks of doing nothing: the moment for a consequence.</summary>
		public bool Neglects(int every) => Still > 0 && Still % every == 0;
	}

	/// <summary>
	/// The pauses people take at work without asking: at most one in an hour. Worked out from the person and the hour, so
	/// nothing has to be saved and time away gives the same pauses.
	/// </summary>
	public static class Pauses
	{
		/// <summary>True when the person takes a pause in this hour; it lasts from minute <paramref name="from"/> to <paramref name="to"/>.</summary>
		public static bool In(ulong person, long hour, double chance, int hourTicks, int least, int most, out int from, out int to)
		{
			from = to = 0;
			var seed = Chance.Mix(unchecked(person * 1000003UL + (ulong)hour));
			if (Chance.Unit(seed) >= chance) return false;
			var length = least + (int)(Chance.Unit(Chance.Mix(seed + 1)) * (most - least + 1));
			from = (int)(Chance.Unit(Chance.Mix(seed + 2)) * (hourTicks - length));
			to = from + length;
			return true;
		}
	}
}
