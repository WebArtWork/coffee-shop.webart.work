using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>Rain, snow and the summer terrace.</summary>
	public static partial class ShopSceneBuilder
	{
		static WeatherView BuildWeather(Transform world)
		{
			var group = ShapeKit.Group(world, "Weather");
			var view = group.gameObject.AddComponent<WeatherView>();
			var random = new System.Random(5);
			Vector3 Place(int i)
			{
				while (true)
				{
					var place = new Vector3((float)random.NextDouble() * 32f - 16f, i * 0.31f % 9f, (float)random.NextDouble() * 24f - 13f);
					if (Mathf.Abs(place.x) > W + 0.6f || Mathf.Abs(place.z) > D + 0.6f) return place;
				}
			}
			var rain = new List<Transform>();
			var snow = new List<Transform>();
			for (var i = 0; i < 90; i++)
			{
				var drop = ShapeKit.Soft(group, "Drop", Place(i), new Vector3(0.03f, 0.55f, 0.03f), Palette.MorningSky, 0.01f, 0.5f);
				var flake = ShapeKit.Ball(group, "Flake", Place(i), Vector3.one * 0.11f, Color.white);
				foreach (var thing in new[] { drop, flake })
				{
					thing.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
					thing.SetActive(false);
				}
				rain.Add(drop.transform);
				snow.Add(flake.transform);
			}
			view.Rain = rain.ToArray();
			view.Snow = snow.ToArray();
			// Four strips around the shop, a little above the grass and the pavement.
			var cover = ShapeKit.Group(group, "SnowCover");
			ShapeKit.Soft(cover, "Back", new Vector3(0f, -0.08f, 14.7f), new Vector3(60f, 0.2f, 18.6f), Color.white, 0.02f);
			ShapeKit.Soft(cover, "Left", new Vector3(-18.7f, -0.08f, -1.4f), new Vector3(22.6f, 0.2f, 13.6f), Color.white, 0.02f);
			ShapeKit.Soft(cover, "Right", new Vector3(18.7f, -0.08f, -1.4f), new Vector3(22.6f, 0.2f, 13.6f), Color.white, 0.02f);
			view.Cover = cover.gameObject;
			cover.gameObject.SetActive(false);
			return view;
		}

		static GameObject BuildTerrace(Transform world)
		{
			var terrace = ShapeKit.Group(world, "Terrace", default, 0f, "props/terrace");
			foreach (var x in new[] { 1.4f, 4.8f })
			{
				var set = ShapeKit.Group(terrace, "TerraceTable", new Vector3(x, 0f, -6.6f), 0f, "furniture/terrace-table");
				ShapeKit.Round(set, "Top", new Vector3(0f, 0.72f, 0f), 0.85f, 0.06f, InteriorLook.Cozy.Wood);
				ShapeKit.Round(set, "Pole", new Vector3(0f, 1.15f, 0f), 0.07f, 2.3f, Palette.Cream);
				ShapeKit.Round(set, "Umbrella", new Vector3(0f, 2.25f, 0f), 2.1f, 0.1f, Palette.Terracotta);
				ShapeKit.Round(set, "UmbrellaTop", new Vector3(0f, 2.36f, 0f), 1.2f, 0.12f, Palette.Cream);
				foreach (var side in new[] { -0.85f, 0.85f })
				{
					ShapeKit.Soft(set, "Seat", new Vector3(side, 0.45f, 0f), new Vector3(0.45f, 0.08f, 0.45f), Palette.Brand, 0.03f);
					ShapeKit.Soft(set, "Back", new Vector3(side * 1.22f, 0.75f, 0f), new Vector3(0.07f, 0.55f, 0.45f), Palette.Brand, 0.02f);
					ShapeKit.Round(set, "Leg", new Vector3(side, 0.22f, 0f), 0.08f, 0.44f, Palette.BrandDark);
				}
			}
			terrace.gameObject.SetActive(false);
			return terrace.gameObject;
		}
	}
}
