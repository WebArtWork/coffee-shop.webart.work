using System.Collections.Generic;
using ITKamianets.Engine.Graybox.EditorTools;
using UnityEngine;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>The five streets: only what stands around the shop differs, the shop itself is the same.</summary>
	public static partial class ShopSceneBuilder
	{
		const float RoadHeight = -0.15f;

		static PlaceView[] Places(Transform world)
		{
			var views = new List<PlaceView>();
			Transform Begin(string id, Color tint)
			{
				var group = ShapeKit.Group(world, "Place " + id, default, 0f, "environment/" + id);
				var view = group.gameObject.AddComponent<PlaceView>();
				view.LocationId = id;
				view.Tint = tint;
				views.Add(view);
				return group;
			}

			// Blocks of flats and a playground.
			var estate = Begin(LocationIds.Estate, Color.white);
			Building(estate, "block-of-flats", new Vector3(-12.5f, 0f, 15.8f), 0.95f);
			Building(estate, "block-of-flats", new Vector3(1.5f, 0f, 18.4f), 1.1f);
			Building(estate, "block-of-flats", new Vector3(15f, 0f, 15f), 0.9f);
			Car(estate, new Vector3(-13f, 0f, -9.9f), "car-green");
			Car(estate, new Vector3(6f, 0f, -9.9f), "car");
			StreetModels.Place(ShapeKit.Group(estate, "Playground", new Vector3(12.5f, 0f, 7.8f), 0f, "props/playground"), "playground", yaw: 12f);
			Tree(estate, new Vector3(-6f, 0f, 9.5f), "fir", 1.2f);
			Tree(estate, new Vector3(8f, 0f, 9.5f), "fir", 1.35f);

			// Glass towers.
			var office = Begin(LocationIds.Office, new Color(0.94f, 0.98f, 1.06f));
			Building(office, "office-glass", new Vector3(-13f, 0f, 16f), 0.93f);
			Building(office, "office-steel", new Vector3(-3.6f, 0f, 16.5f), 0.95f);
			Building(office, "office-glass", new Vector3(6f, 0f, 16.6f), 1.05f);
			Building(office, "office-steel", new Vector3(15.3f, 0f, 15.5f), 0.86f);
			foreach (var x in new[] { -16f, -7f, 7f, 17f }) Tree(office, new Vector3(x, 0f, 9.5f), "poplar", 1.1f);

			// One long building with a sign, and its parking.
			var mall = Begin(LocationIds.Mall, new Color(1.03f, 1f, 1f));
			foreach (var x in new[] { -6.5f, 10.5f }) Building(mall, "shopping-centre", new Vector3(x, 0f, 16.4f), 1f);
			Sign(mall, "SHOPPING CENTRE", new Vector3(2f, 4.42f, 10.95f), 0.085f, Palette.Cream);
			Car(mall, new Vector3(-13f, 0f, -11.6f), "car");
			Car(mall, new Vector3(3f, 0f, -14.4f), "car-green");
			Car(mall, new Vector3(12f, 0f, -11.6f), "car-amber");

			// Narrow old houses with roofs, and a clock tower.
			var town = Begin(LocationIds.OldTown, new Color(1.06f, 1f, 0.94f));
			for (var i = 0; i < 7; i++)
			{
				var gable = i % 2 == 0;
				Building(town, gable ? "old-house-gable" : "old-house-flat", new Vector3(-16f + i * 5f, 0f, gable ? 14.2f : 13.7f), 1f + i * 7 % 3 * 0.05f);
			}
			Building(town, "clock-tower", new Vector3(6.5f, 0f, 21f), 1.1f);

			// A platform, a train and a bus stop.
			var station = Begin(LocationIds.Kiosk, new Color(0.98f, 0.99f, 1.02f));
			Building(station, "station-building", new Vector3(-9f, 0f, 16f), 1f);
			Sign(station, "STATION", new Vector3(-9f, 4.3f, 12.38f), 0.055f, Palette.Brand);
			ShapeKit.Soft(station, "Platform", new Vector3(10f, 0.3f, 12.5f), new Vector3(22f, 0.7f, 2.6f), Palette.Pavement, 0.04f);
			for (var i = 0; i < 3; i++) StreetModels.Place(ShapeKit.Group(station, "Wagon", new Vector3(3.6f + i * 9f, 0f, 15.4f), 0f, "vehicles/train-wagon"), "train-wagon", smoothness: 0.35f);
			StreetModels.Place(ShapeKit.Group(station, "BusStop", new Vector3(14f, 0f, -7f), 0f, "props/bus-stop"), "bus-stop", smoothness: 0.3f);

			foreach (var view in views) view.gameObject.SetActive(view.LocationId == LocationIds.Estate);
			return views.ToArray();
		}

		/// <summary>What somebody sees who looks out of the door: the pavement on the other side of the road, and the houses of each place.</summary>
		static GameObject[] BuildAcross(PlaceView[] places)
		{
			var all = new List<GameObject>();
			Transform Begin(Transform parent)
			{
				var side = ShapeKit.Group(parent, "Across", default, 0f, "environment/across");
				all.Add(side.gameObject);
				return side;
			}
			var street = Begin(places[0].transform.parent);
			ShapeKit.Soft(street, "FarPavement", new Vector3(0f, -0.2f, -19.2f), new Vector3(100f, 0.36f, 3.6f), Palette.Pavement, 0.03f);
			ShapeKit.Soft(street, "FarGrass", new Vector3(0f, -0.3f, -41f), new Vector3(140f, 0.4f, 40.2f), Palette.Grass, 0.02f);
			foreach (var x in new[] { -40f, 40f }) ShapeKit.Soft(street, "FarRoad", new Vector3(x, -0.3f, -13f), new Vector3(20f, 0.3f, 9f), Palette.Road, 0.02f);
			foreach (var x in new[] { -24f, -14.5f, 0.5f, 9f, 19f }) Tree(street, new Vector3(x, -0.1f, -22.4f), x < 0f ? "maple" : "chestnut", 1.1f);
			foreach (var x in new[] { -9.3f, 9.3f }) StreetLamp(street, new Vector3(x, 0f, -18.4f));

			var rows = new Dictionary<string, (string[] Houses, float Step, float Z)>
			{
				[LocationIds.Estate] = (new[] { "block-of-flats" }, 14f, -31f),
				[LocationIds.Office] = (new[] { "office-steel", "office-glass" }, 10.5f, -31f),
				[LocationIds.Mall] = (new[] { "block-of-flats", "office-steel" }, 13f, -32f),
				[LocationIds.OldTown] = (new[] { "old-house-flat", "old-house-gable" }, 5f, -27f),
				[LocationIds.Kiosk] = (new[] { "old-house-gable", "old-house-flat", "block-of-flats" }, 10f, -30f),
			};
			foreach (var place in places)
			{
				var (houses, step, z) = rows[place.LocationId];
				var side = Begin(place.transform);
				var half = Mathf.CeilToInt(32f / step);
				for (var i = -half; i <= half; i++)
					StreetModels.Place(ShapeKit.Group(side, "Building", new Vector3(ShopPlaces.DoorX + i * step, 0f, z), 180f, "buildings/" + houses[(i + half) % houses.Length]), houses[(i + half) % houses.Length], size: 1f + (i + half) % 3 * 0.05f);
			}
			foreach (var side in all) side.SetActive(false);
			return all.ToArray();
		}

		static void Building(Transform parent, string id, Vector3 position, float size) =>
			StreetModels.Place(ShapeKit.Group(parent, "Building", position, 0f, "buildings/" + id), id, size: size);

		static void Car(Transform parent, Vector3 position, string colours)
		{
			var car = ShapeKit.Group(parent, "Car", position, 0f, "vehicles/car");
			// On the road, which is lower than the pavement, with the nose to the right.
			StreetModels.Place(car, "car", colours, yaw: -90f, smoothness: 0.5f).transform.localPosition = new Vector3(0f, RoadHeight, 0f);
		}
	}
}
