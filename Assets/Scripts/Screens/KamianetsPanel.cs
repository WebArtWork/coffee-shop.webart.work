using System;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// IT Kamianets (https://itkamianets.com): people who look for work, businesses and jobs of the city.
	/// In the software it says what it is; the people to hire are in the team.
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

		public static void Fill(UiKit kit, RectTransform panel, float x, float y, float width, Action people)
		{
			var card = kit.Card("Kamianets", panel, x, y, width, 616, Palette.Oat);
			Head(kit, card, width, 96);
			kit.Text(card, "The people, the businesses and the jobs of the city in one place. It costs your shop nothing.", 22, 122, width - 44, 58, 22, Palette.Ink, TextAnchor.UpperLeft);
			var top = 190f;
			void Row(string name, string about, Action open)
			{
				var row = kit.Card("Part", card, 14, top, width - 28, 130, Palette.Cream);
				kit.Text(row, name, 20, 12, 400, 38, 26, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				kit.Text(row, about, 20, 54, open == null ? width - 68 : width - 270, 66, 21, Palette.Muted, TextAnchor.UpperLeft);
				if (open != null) kit.Button(row, "Hire people", width - 28 - 214, 34, 198, 62, UiKit.Look.Primary, open, 23).name = "Kamianets people";
				top += 140f;
			}
			Row("Employees", "People who look for work, with what they can do. Hire them straight from the list.", people);
			Row("Businesses", "Coffee shops, suppliers and other businesses of the city. Yours is one of them.", null);
			Row("Jobs", "The free places of your shop are here by themselves, and people answer.", null);
		}
	}
}
