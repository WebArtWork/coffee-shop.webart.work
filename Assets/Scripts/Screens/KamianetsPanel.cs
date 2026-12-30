using System;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// IT Kamianets (https://itkamianets.com): people who look for work, businesses and jobs of the city.
	/// It stands in the team, above the people to hire.
	/// </summary>
	public static class KamianetsPanel
	{
		public const string Name = "IT Kamianets";

		/// <summary>The logo, the name and the way to the real site.</summary>
		public static void Head(UiKit kit, RectTransform card, float width, float logo)
		{
			kit.Picture(card, "Logo", "it-kamianets", 14, 10, logo);
			kit.Text(card, Name, logo + 30, logo / 2 - 32, 330, 44, 32, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			kit.Text(card, "Employees, businesses and jobs", logo + 30, logo / 2 + 10, width - logo - 270, 30, 20, Palette.Good, TextAnchor.MiddleLeft, true, false);
			kit.Button(card, "itkamianets.com", width - 224, logo / 2 - 14, 210, 48, UiKit.Look.Quiet, () => Application.OpenURL("https://itkamianets.com"), 21).name = "Kamianets site";
		}
	}
}
