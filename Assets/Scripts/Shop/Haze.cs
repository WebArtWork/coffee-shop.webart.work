using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The end of the street, seen from the door: far houses fade into the sky and get soft, so nobody sees where the world stops.
	/// Only in first person. From above the camera itself stands so far away that the shop would fade.
	/// </summary>
	public sealed class Haze : MonoBehaviour
	{
		public Camera Lens;
		public Behaviour Blur;
		public float From = 18f;
		public float To = 78f;

		void OnEnable()
		{
			// The blur costs a phone more than it gives.
			Blur.enabled = !Application.isMobilePlatform;
			RenderSettings.fogMode = FogMode.Linear;
			RenderSettings.fogStartDistance = From;
			RenderSettings.fogEndDistance = To;
			LateUpdate();
			RenderSettings.fog = true;
		}

		void OnDisable() => RenderSettings.fog = false;

		/// <summary>The sky changes with the hour and the weather.</summary>
		void LateUpdate() => RenderSettings.fogColor = Lens.backgroundColor;
	}
}
