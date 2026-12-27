using System.Collections.Generic;

namespace ITKamianets.Engine.Service
{
	/// <summary>Somebody who waits. Plain data for the save.</summary>
	public sealed class Waiter
	{
		public long Number;
		/// <summary>When they came, in ticks of the business.</summary>
		public long Since;
		/// <summary>How many ticks they wait before they give up.</summary>
		public int Patience;

		public long Waited(long now) => now - Since;
		/// <summary>0 when they have just come, 1 when they leave.</summary>
		public double Annoyed(long now) => Patience <= 0 ? 1 : System.Math.Min(1, Waited(now) / (double)Patience);
	}

	/// <summary>A line of people where nobody waits for ever. The list belongs to the save of the game; these are only the rules.</summary>
	public static class WaitingLine
	{
		/// <summary>How long this person waits: between the two numbers, and always the same for the same person.</summary>
		public static int Patience(long number, int least, int most) => least + (int)(Chance.Of(number, 11) * (most - least + 1));

		/// <summary>The first who waited too long, from <paramref name="start"/> on; -1 when everybody still waits.</summary>
		public static int WhoLeaves(List<Waiter> line, long now, int start = 0)
		{
			for (var i = start; i < line.Count; i++)
				if (now - line[i].Since >= line[i].Patience) return i;
			return -1;
		}
	}
}
