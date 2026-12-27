namespace ITKamianets.Engine.Service
{
	/// <summary>
	/// Numbers that look random and are the same on every device and at any time: worked out from a guest or day number, never
	/// drawn from a generator. That is what makes time away equal to time watched.
	/// </summary>
	public static class Chance
	{
		public static ulong Mix(ulong x)
		{
			unchecked
			{
				x += 0x9E3779B97F4A7C15UL;
				x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
				x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
				return x ^ (x >> 31);
			}
		}

		/// <summary>0 to 1 from a mixed number.</summary>
		public static double Unit(ulong x) => (x >> 11) / (double)(1UL << 53);

		/// <summary>0 to 1 for the n-th event of a kind; <paramref name="kind"/> keeps different questions about the same number apart.</summary>
		public static double Of(long number, ulong kind)
		{
			unchecked { return Unit(Mix((ulong)number * 2654435761UL + kind * 7919UL)); }
		}

		/// <summary>The same number for the same text on every device, unlike GetHashCode.</summary>
		public static ulong Hash(string text)
		{
			unchecked
			{
				var hash = 14695981039346656037UL;
				foreach (var c in text) hash = (hash ^ c) * 1099511628211UL;
				return hash % 1000003;
			}
		}
	}
}
