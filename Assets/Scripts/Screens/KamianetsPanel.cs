using System;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// IT Kamianets, where people, businesses and jobs of the city will be. It does not exist yet, so nothing here can be bought.
	/// The software shows all of it, the team only what is about people.
	/// </summary>
	public static class KamianetsPanel
	{
		const float RowHeight = 104f;

		/// <summary><paramref name="people"/>: goes to the people who look for a job already; null in the software.</summary>
		public static void Fill(UiKit kit, RectTransform panel, float x, float y, float width, Action people)
		{
			var card = kit.Card("Kamianets", panel, x, y, width, 616, Palette.Oat);
			kit.Picture(card, "Logo", "it-kamianets", 18, 12, 104);
			kit.Text(card, "IT Kamianets", 138, 16, 330, 44, 34, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var soon = kit.Card("Soon", card, width - 226, 20, 206, 40, Palette.Amber, 0.6f);
			kit.Text(soon, "Not available yet", 10, 0, 186, 40, 20, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			kit.Text(card, "IT company of Kamianets-Podilskyi", 138, 62, width - 160, 32, 21, Palette.Good, TextAnchor.MiddleLeft, true, false);
			kit.Text(card, "Makes software for the businesses of the city, and teaches the people who will work in them.", 22, 126, width - 44, 58, 22, Palette.Ink, TextAnchor.UpperLeft);
			var top = 194f;
			void Row(string name, string about)
			{
				var row = kit.Card("Part", card, 14, top, width - 28, RowHeight, Palette.Cream);
				kit.Text(row, name, 20, 6, 400, 38, 26, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				kit.Text(row, about, 20, 44, width - 200, 54, 20, Palette.Muted, TextAnchor.UpperLeft);
				UiKit.SetState(kit.Button(row, "Soon", width - 28 - 132, 26, 116, 52, UiKit.Look.Quiet, () => { }, 21), false, UiKit.Look.Quiet, "Soon");
				top += RowHeight + 8f;
			}
			Row("Employees", "People who look for work, with what they can do. You will invite them to your team.");
			if (people == null) Row("Businesses", "The page of your coffee shop among the businesses of the city: partners and suppliers find you.");
			Row("Jobs", "You write whom you need, and people answer: a barista, a cashier, a waiter.");
			if (people != null)
			{
				kit.Text(card, "Until then people who look for a job come to you by themselves.", 22, top, width - 270, RowHeight, 21, Palette.Ink, TextAnchor.MiddleLeft);
				kit.Button(card, "Hire people", width - 234, top + 22, 220, 60, UiKit.Look.Primary, people, 23).name = "Kamianets people";
			}
			kit.Button(card, "itkamianets.com", 14, 540, width - 28, 58, UiKit.Look.Quiet, () => Application.OpenURL("https://itkamianets.com"), 23).name = "Kamianets site";
		}
	}
}
