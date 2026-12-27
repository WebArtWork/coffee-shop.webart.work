using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>A place in the scene where work is done. Its own position is what the player looks at.</summary>
	public sealed class WorkSpot : MonoBehaviour
	{
		public Spot Id;
		public int Index;
		/// <summary>Where the player stands to work here.</summary>
		public Vector3 Stand;
		/// <summary>How far from <see cref="Stand"/> it still works, in metres.</summary>
		public float Reach = 1.05f;
	}
}
