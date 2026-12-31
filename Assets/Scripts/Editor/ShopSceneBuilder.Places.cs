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

		const float NearKerb = -8.4f;
		const float FarKerb = -17.45f;
		/// <summary>From here on each side the houses of the street stand on our side of the road too.</summary>
		const float FirstNeighbour = 21f;
		/// <summary>The road ends at a house: behind it there is only haze.</summary>
		const float StreetEnd = 62f;
		const float GroundEnd = 90f;

		static void Kerb(Transform parent, float x, float length, float z) =>
			ShapeKit.Soft(parent, "Kerb", new Vector3(x, -0.2f, z), new Vector3(length, 0.38f, 0.24f), Color.Lerp(Palette.Pavement, Palette.Ink, 0.18f), 0.03f);

		/// <summary>
		/// What somebody sees who looks out of the door: the other side of the road, the neighbours of the shop, and a street
		/// that goes on in both directions until a house closes it. Shown only in first person, together with <see cref="Haze"/>.
		/// </summary>
		static GameObject[] BuildAcross(PlaceView[] places, Transform snow, Camera lens)
		{
			var all = new List<GameObject> { BuildHaze(lens) };
			Transform Begin(Transform parent)
			{
				var side = ShapeKit.Group(parent, "Across", default, 0f, "environment/across");
				all.Add(side.gameObject);
				return side;
			}
			const float wing = GroundEnd - 30f, middle = 30f + wing / 2f;
			var lawn = ShapeKit.Lawn();
			void Ground(Transform parent, string name, Material material, float left, float right, float front, float back, float top) =>
				ShapeKit.Soft(parent, name, new Vector3((left + right) / 2f, top - 0.1f, (front + back) / 2f), new Vector3(right - left, 0.2f, back - front), Color.white, 0.02f).GetComponent<Renderer>().sharedMaterial = material;

			var street = Begin(places[0].transform.parent);
			ShapeKit.Soft(street, "FarPavement", new Vector3(0f, -0.2f, -19.2f), new Vector3(GroundEnd * 2f, 0.36f, 3.6f), Palette.Pavement, 0.03f);
			Ground(street, "FarGrass", lawn, -GroundEnd, GroundEnd, -GroundEnd, -20.9f, -0.06f);
			Ground(street, "BackGrass", lawn, -GroundEnd, GroundEnd, 24f, GroundEnd, LawnHeight);
			Kerb(street, 0f, GroundEnd * 2f, FarKerb);
			foreach (var way in new[] { -1f, 1f })
			{
				ShapeKit.Soft(street, "FarRoad", new Vector3(way * middle, -0.3f, -13f), new Vector3(wing, 0.3f, 9f), Palette.Road, 0.02f);
				ShapeKit.Soft(street, "NearPavement", new Vector3(way * middle, -0.2f, (LawnFront - 8.3f) / 2f), new Vector3(wing, 0.36f, LawnFront + 8.3f), Palette.Pavement, 0.03f);
				Ground(street, "NearGrass", lawn, way > 0f ? 30f : -GroundEnd, way > 0f ? GroundEnd : -30f, LawnFront, 24f, LawnHeight);
				Kerb(street, way * middle, wing, NearKerb);
				for (var x = 32f; x < StreetEnd - 3f; x += 4f) ShapeKit.Soft(street, "Line", new Vector3(way * x, -0.145f, -13f), new Vector3(1.8f, 0.02f, 0.16f), Palette.Oat, 0.005f);
				foreach (var x in new[] { 27f, 45f }) StreetLamp(street, new Vector3(way * x, 0f, -8f));
				foreach (var x in new[] { 9.3f, 27f, 45f }) StreetLamp(street, new Vector3(way * x, 0f, -18.4f));
				foreach (var x in new[] { 18.6f, 33f, 47f }) Tree(street, new Vector3(way * x, LawnHeight, -2.6f), x < 30f ? "chestnut" : "maple", 1.15f);
				foreach (var x in new[] { 31f, 40f, 50f }) Tree(street, new Vector3(way * x, -0.06f, -22.4f), x < 45f ? "maple" : "chestnut", 1.15f);
			}
			foreach (var x in new[] { -24f, -14.5f, 0.5f, 9f, 19f }) Tree(street, new Vector3(x, -0.06f, -22.4f), x < 0f ? "maple" : "chestnut", 1.1f);
			// Parked on both sides of the road.
			foreach (var (x, colours) in new[] { (-41f, "car"), (-27f, "car-amber"), (29f, "car-green"), (38f, "car-amber") }) Car(street, new Vector3(x, 0f, -9.9f), colours);
			foreach (var (x, colours) in new[] { (-34f, "car-green"), (-19f, "car"), (16f, "car-amber"), (33f, "car") }) Car(street, new Vector3(x, 0f, -16.1f), colours);

			var rows = new Dictionary<string, (string[] Houses, float Gap)>
			{
				[LocationIds.Estate] = (new[] { "block-of-flats" }, 3f),
				[LocationIds.Office] = (new[] { "office-steel", "office-glass" }, 1.6f),
				[LocationIds.Mall] = (new[] { "block-of-flats", "office-steel" }, 2.4f),
				[LocationIds.OldTown] = (new[] { "old-house-flat", "old-house-gable" }, 0.15f),
				[LocationIds.Kiosk] = (new[] { "old-house-gable", "old-house-flat", "block-of-flats" }, 2f),
			};
			foreach (var place in places)
			{
				var (houses, gap) = rows[place.LocationId];
				var side = Begin(place.transform);
				// Opposite, and a second row that closes the gaps of the first one.
				Houses(side, houses, gap, -StreetEnd, StreetEnd, -26f, 180f);
				Houses(side, houses, gap, -StreetEnd - 5f, StreetEnd, -42f, 180f);
				// Behind the houses that are seen from above too.
				Houses(side, houses, gap, -StreetEnd, StreetEnd, 32f, 0f);
				foreach (var way in new[] { -1f, 1f })
				{
					Houses(side, houses, gap, way > 0f ? FirstNeighbour : -StreetEnd, way > 0f ? StreetEnd : -FirstNeighbour, -0.4f, 0f);
					// Across the road, so it does not run into nothing.
					var end = ShapeKit.Group(side, "StreetEnd", new Vector3(way * StreetEnd, 0f, -13f), way * 90f);
					Houses(end, houses, gap, -24f, 24f, 0f, 0f);
				}
			}

			// The same snow as in front of the shop. It lies there only while the cover of the weather does.
			var cover = Begin(snow);
			var thin = ShapeKit.SnowyLawn();
			var white = ShapeKit.Paint(Color.white);
			Ground(cover, "FarPavement", white, -GroundEnd, GroundEnd, -20.9f, -17.6f, 0f);
			Ground(cover, "FarGrass", thin, -GroundEnd, GroundEnd, -GroundEnd, -20.9f, -0.02f);
			Ground(cover, "BackGrass", thin, -GroundEnd, GroundEnd, 24f, GroundEnd, 0.02f);
			foreach (var way in new[] { -1f, 1f })
			{
				float left = way > 0f ? 30f : -GroundEnd, right = way > 0f ? GroundEnd : -30f;
				Ground(cover, "NearPavement", white, left, right, -8.2f, LawnFront, 0.02f);
				Ground(cover, "NearGrass", thin, left, right, LawnFront, 24f, 0.02f);
			}
			foreach (var side in all) side.SetActive(false);
			return all.ToArray();
		}

		/// <summary>A row of houses from <paramref name="left"/> to <paramref name="right"/>, all with their front on one line.</summary>
		/// <param name="yaw">0 when they look against the z axis, 180 when they look along it.</param>
		static void Houses(Transform parent, string[] ids, float gap, float left, float right, float front, float yaw)
		{
			var places = new List<(string Id, float X, float Depth, float Size)>();
			var x = left;
			for (var i = 0; ; i++)
			{
				var id = ids[i % ids.Length];
				var size = 1f + i % 3 * 0.05f;
				var room = StreetModels.SizeOf(id) * size;
				if (x + room.x > right) break;
				places.Add((id, x + room.x / 2f, room.z / 2f, size));
				x += room.x + gap;
			}
			// What is left over goes to both ends.
			var shift = (right - x + gap) / 2f;
			foreach (var (id, at, depth, size) in places)
				StreetModels.Place(ShapeKit.Group(parent, "Building", new Vector3(at + shift, 0f, front + (yaw == 0f ? depth : -depth)), yaw, "buildings/" + id), id, size: size);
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
