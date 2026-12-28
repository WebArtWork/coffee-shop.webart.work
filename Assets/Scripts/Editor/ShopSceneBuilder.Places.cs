using System.Collections.Generic;
using ITKamianets.Engine.Graybox.EditorTools;
using UnityEngine;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>The five streets: only what stands around the shop differs, the shop itself is the same.</summary>
	public static partial class ShopSceneBuilder
	{
		static readonly Color Concrete = new Color(0.80f, 0.78f, 0.74f);
		static readonly Color WindowBlue = new Color(0.56f, 0.70f, 0.78f);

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
			Block(estate, new Vector3(-12f, 0f, 14f), new Vector3(9f, 9f, 3.4f), Concrete, 5, 5, Palette.Cream);
			Block(estate, new Vector3(1.5f, 0f, 16f), new Vector3(11f, 11f, 3.4f), Palette.Oat, 6, 6, Palette.Cream);
			Block(estate, new Vector3(15f, 0f, 13.5f), new Vector3(8f, 7.5f, 3.4f), Concrete, 4, 4, Palette.Cream);
			var yard = ShapeKit.Group(estate, "Playground", new Vector3(11.5f, 0f, 7.5f), 20f, "props/playground");
			foreach (var x in new[] { -1f, 1f }) ShapeKit.Round(yard, "Post", new Vector3(x, 0.8f, 0f), 0.12f, 1.6f, Palette.Terracotta);
			ShapeKit.Soft(yard, "Bar", new Vector3(0f, 1.6f, 0f), new Vector3(2.2f, 0.12f, 0.12f), Palette.Amber, 0.03f);
			ShapeKit.Soft(yard, "Swing", new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.07f, 0.3f), Palette.Brand, 0.02f);
			ShapeKit.Soft(yard, "Sand", new Vector3(3f, 0.06f, 0f), new Vector3(2f, 0.14f, 2f), Palette.Amber, 0.03f);

			// Glass towers.
			var office = Begin(LocationIds.Office, new Color(0.94f, 0.98f, 1.06f));
			Block(office, new Vector3(-12f, 0f, 14f), new Vector3(7f, 13f, 5f), WindowBlue, 5, 9, Palette.MorningSky);
			Block(office, new Vector3(-2.5f, 0f, 16f), new Vector3(7.5f, 10f, 5f), Palette.Steel, 5, 7, Palette.MorningSky);
			Block(office, new Vector3(7f, 0f, 14.5f), new Vector3(7f, 15f, 5f), WindowBlue, 5, 10, Palette.MorningSky);
			Block(office, new Vector3(16f, 0f, 13f), new Vector3(6f, 9f, 5f), Palette.Steel, 4, 6, Palette.MorningSky);

			// One long building with a sign, and its parking.
			var mall = Begin(LocationIds.Mall, new Color(1.03f, 1f, 1f));
			ShapeKit.Soft(mall, "Hall", new Vector3(2f, 3f, 15f), new Vector3(34f, 6f, 8f), Palette.Cream, 0.1f);
			ShapeKit.Soft(mall, "Band", new Vector3(2f, 5.4f, 10.9f), new Vector3(34.2f, 1f, 0.3f), Palette.Terracotta, 0.05f);
			for (var x = -12f; x <= 16f; x += 4f) ShapeKit.Soft(mall, "Glass", new Vector3(x, 2f, 10.95f), new Vector3(3.2f, 3.4f, 0.2f), WindowBlue, 0.04f, 0.5f);
			Sign(mall, "SHOPPING CENTRE", new Vector3(2f, 5.4f, 10.7f), 0.11f, Palette.Cream);
			Car(mall, new Vector3(-13f, 0f, -11.6f), Palette.Terracotta);
			Car(mall, new Vector3(3f, 0f, -14.4f), Palette.Brand);
			Car(mall, new Vector3(12f, 0f, -11.6f), Palette.Amber);

			// Narrow old houses with roofs, and a clock tower.
			var town = Begin(LocationIds.OldTown, new Color(1.06f, 1f, 0.94f));
			var walls = new[] { Palette.Terracotta, Palette.Oat, Palette.Tops[2], Palette.Leaf, Palette.Amber, Palette.Tops[1], Palette.Cream };
			for (var i = 0; i < 7; i++) House(town, new Vector3(-17f + i * 5.4f, 0f, 12.5f + i % 2), 4.8f + i * 7 % 3 * 0.8f, walls[i]);
			var tower = ShapeKit.Group(town, "ClockTower", new Vector3(4f, 0f, 18f), 0f, "buildings/clock-tower");
			ShapeKit.Soft(tower, "Tower", new Vector3(0f, 5.5f, 0f), new Vector3(3f, 11f, 3f), Palette.Oat, 0.08f);
			ShapeKit.Round(tower, "Clock", new Vector3(0f, 9.4f, -1.5f), 1.6f, 0.2f, Palette.Cream).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			Roof(tower, 11f, 3.4f, Palette.BrandDark);

			// A platform, a train and a bus stop.
			var station = Begin(LocationIds.Kiosk, new Color(0.98f, 0.99f, 1.02f));
			ShapeKit.Soft(station, "Station", new Vector3(-9f, 2.6f, 15f), new Vector3(14f, 5.2f, 5f), Palette.Oat, 0.08f);
			ShapeKit.Soft(station, "StationRoof", new Vector3(-9f, 5.4f, 15f), new Vector3(15f, 0.5f, 6f), Palette.Brand, 0.08f);
			Sign(station, "STATION", new Vector3(-9f, 4.2f, 12.4f), 0.11f, Palette.Brand);
			ShapeKit.Soft(station, "Platform", new Vector3(10f, 0.3f, 12.5f), new Vector3(22f, 0.7f, 2.6f), Palette.Pavement, 0.04f);
			for (var i = 0; i < 3; i++)
			{
				var x = 3f + i * 7.4f;
				ShapeKit.Soft(station, "Wagon", new Vector3(x, 2f, 15.4f), new Vector3(7f, 3f, 2.6f), Palette.Tops[1], 0.2f);
				for (var w = -2; w <= 2; w++) ShapeKit.Soft(station, "Window", new Vector3(x + w * 1.3f, 2.4f, 14.06f), new Vector3(0.9f, 0.9f, 0.08f), Palette.MorningSky, 0.03f);
			}
			var stop = ShapeKit.Group(station, "BusStop", new Vector3(10f, 0f, -8f), 0f, "props/bus-stop");
			foreach (var x in new[] { -1.4f, 1.4f }) ShapeKit.Soft(stop, "Post", new Vector3(x, 1.2f, 0f), new Vector3(0.1f, 2.4f, 0.1f), Palette.BrandDark, 0.02f);
			ShapeKit.Soft(stop, "Roof", new Vector3(0f, 2.45f, -0.3f), new Vector3(3.2f, 0.12f, 1.4f), Palette.Brand, 0.03f);
			ShapeKit.Soft(stop, "Bench", new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.1f, 0.4f), InteriorLook.Cozy.Wood, 0.03f);

			foreach (var view in views) view.gameObject.SetActive(view.LocationId == LocationIds.Estate);
			return views.ToArray();
		}

		static void Block(Transform parent, Vector3 position, Vector3 size, Color wall, int columns, int floors, Color window)
		{
			var block = ShapeKit.Group(parent, "Building", position, 0f, "buildings/block");
			ShapeKit.Soft(block, "Walls", new Vector3(0f, size.y / 2f, 0f), size, wall, 0.08f);
			// Whole rows of glass: hundreds of single windows would be hundreds of objects.
			for (var f = 0; f < floors; f++) ShapeKit.Soft(block, "Windows", new Vector3(0f, (f + 0.6f) * size.y / floors, -size.z / 2f), new Vector3(size.x * 0.86f, size.y / floors * 0.45f, 0.1f), window, 0.02f, 0.5f);
			for (var c = 1; c < columns; c++) ShapeKit.Soft(block, "Pillar", new Vector3((c / (float)columns - 0.5f) * size.x * 0.9f, size.y / 2f, -size.z / 2f - 0.04f), new Vector3(size.x * 0.05f, size.y * 0.98f, 0.12f), wall, 0.02f);
		}

		static void House(Transform parent, Vector3 position, float height, Color wall)
		{
			var house = ShapeKit.Group(parent, "House", position, 0f, "buildings/old-house");
			ShapeKit.Soft(house, "Walls", new Vector3(0f, height / 2f, 0f), new Vector3(4.6f, height, 4f), wall, 0.08f);
			for (var f = 0; f < 2; f++)
				foreach (var x in new[] { -1.3f, 0f, 1.3f }) ShapeKit.Soft(house, "Window", new Vector3(x, height * (0.35f + 0.38f * f), -2.02f), new Vector3(0.7f, 1f, 0.1f), Palette.Cream, 0.03f);
			Roof(house, height, 4.9f, Palette.Terracotta);
		}

		static void Roof(Transform parent, float height, float width, Color colour)
		{
			// A cube on its edge is a roof from the street.
			var roof = ShapeKit.Soft(parent, "Roof", new Vector3(0f, height, 0f), new Vector3(width * 0.71f, width * 0.71f, width * 0.86f), colour, 0.05f);
			roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
		}

		static void Car(Transform parent, Vector3 position, Color colour)
		{
			var car = ShapeKit.Group(parent, "Car", position, 0f, "vehicles/car");
			ShapeKit.Soft(car, "Body", new Vector3(0f, 0.55f, 0f), new Vector3(3.6f, 0.7f, 1.6f), colour, 0.2f, 0.5f);
			ShapeKit.Soft(car, "Cabin", new Vector3(-0.2f, 1.1f, 0f), new Vector3(2f, 0.6f, 1.4f), WindowBlue, 0.18f, 0.5f);
			foreach (var x in new[] { -1.1f, 1.1f })
				foreach (var z in new[] { -0.75f, 0.75f }) ShapeKit.Ball(car, "Wheel", new Vector3(x, 0.25f, z), new Vector3(0.6f, 0.6f, 0.2f), Palette.Ink);
		}
	}
}
