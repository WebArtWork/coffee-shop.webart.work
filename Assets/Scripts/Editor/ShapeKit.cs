using System.Collections.Generic;
using System.IO;
using ITKamianets.Engine.Graybox;
using ITKamianets.Engine.Graybox.EditorTools;
using UnityEditor;
using UnityEngine;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>
	/// The shapes everything is made of: boxes with soft edges next to 3d-unity-graybox's plain primitives, a material per
	/// colour and a few drawn textures. All of it is saved under <c>Assets/Generated</c> and made again by every build of the scene.
	/// </summary>
	public static class ShapeKit
	{
		public const string Folder = "Assets/Generated";
		const string MeshPath = Folder + "/Shapes.asset";
		const string MaterialFolder = Folder + "/Materials";

		static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

		public static void Begin()
		{
			Meshes.Clear();
			GrayboxBuilder.EnsureFolder(Folder);
			GrayboxBuilder.EnsureFolder(MaterialFolder);
			if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) != null) AssetDatabase.DeleteAsset(MeshPath);
		}

		public static Material Paint(Color colour, float smoothness = 0.18f) =>
			GrayboxBuilder.Mat("Paint-" + ColorUtility.ToHtmlStringRGB(colour) + "-" + Mathf.RoundToInt(smoothness * 100f), colour, MaterialFolder, smoothness);

		public static Material Glow(Color colour, float strength)
		{
			var material = GrayboxBuilder.Mat("Glow-" + ColorUtility.ToHtmlStringRGB(colour), colour, MaterialFolder);
			material.EnableKeyword("_EMISSION");
			material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
			material.SetColor("_EmissionColor", colour * strength);
			return material;
		}

		/// <summary>A box with soft edges, centred on <paramref name="position"/>.</summary>
		public static GameObject Soft(Transform parent, string name, Vector3 position, Vector3 size, Color colour, float radius = 0.05f, float smoothness = 0.18f)
		{
			var shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
			shape.transform.SetParent(parent, false);
			shape.transform.localPosition = position;
			shape.GetComponent<MeshFilter>().sharedMesh = SoftBox(size, radius);
			shape.GetComponent<MeshRenderer>().sharedMaterial = Paint(colour, smoothness);
			return shape;
		}

		public static GameObject Round(Transform parent, string name, Vector3 position, float diameter, float height, Color colour, float smoothness = 0.18f) =>
			GrayboxBuilder.Prim(PrimitiveType.Cylinder, name, parent, position, new Vector3(diameter, height * 0.5f, diameter), Paint(colour, smoothness));

		public static GameObject Ball(Transform parent, string name, Vector3 position, Vector3 size, Color colour) =>
			GrayboxBuilder.Prim(PrimitiveType.Sphere, name, parent, position, size, Paint(colour));

		public static Transform Group(Transform parent, string name, Vector3 position = default, float yaw = 0f, string assetId = null)
		{
			var group = new GameObject(name).transform;
			group.SetParent(parent, false);
			group.localPosition = position;
			group.localRotation = Quaternion.Euler(0f, yaw, 0f);
			// The id a real model will replace this shape by later.
			if (assetId != null) group.gameObject.AddComponent<AssetIdTag>().Id = assetId;
			return group;
		}

		static Mesh SoftBox(Vector3 size, float radius)
		{
			radius = Mathf.Min(radius, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.49f);
			var key = size.ToString("F3") + radius.ToString("F3");
			if (Meshes.TryGetValue(key, out var mesh)) return mesh;

			var half = size * 0.5f;
			var core = half - Vector3.one * radius;
			var vertices = new List<Vector3>();
			var normals = new List<Vector3>();
			var uv = new List<Vector2>();
			var triangles = new List<int>();
			for (var axis = 0; axis < 3; axis++)
				for (var side = -1; side <= 1; side += 2)
				{
					var u = (axis + 1) % 3;
					var v = (axis + 2) % 3;
					var us = Cuts(half[u], radius);
					var vs = Cuts(half[v], radius);
					var start = vertices.Count;
					foreach (var b in vs)
						foreach (var a in us)
						{
							var point = Vector3.zero;
							point[axis] = half[axis] * side;
							point[u] = a;
							point[v] = b;
							// Every point is pulled onto a sphere around the nearest point of the inner box.
							var inner = new Vector3(Mathf.Clamp(point.x, -core.x, core.x), Mathf.Clamp(point.y, -core.y, core.y), Mathf.Clamp(point.z, -core.z, core.z));
							var normal = (point - inner).normalized;
							vertices.Add(inner + normal * radius);
							normals.Add(normal);
							uv.Add(new Vector2(a, b));
						}
					for (var j = 0; j < vs.Length - 1; j++)
						for (var i = 0; i < us.Length - 1; i++)
						{
							var p = start + j * us.Length + i;
							var q = p + us.Length;
							if (side > 0) triangles.AddRange(new[] { p, p + 1, q + 1, p, q + 1, q });
							else triangles.AddRange(new[] { p, q + 1, p + 1, p, q, q + 1 });
						}
				}

			mesh = new Mesh { name = "Soft " + size.ToString("F2") };
			mesh.SetVertices(vertices);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateBounds();
			if (Meshes.Count == 0) AssetDatabase.CreateAsset(mesh, MeshPath);
			else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
			Meshes[key] = mesh;
			return mesh;
		}

		static float[] Cuts(float half, float radius) => new[] { -half, -half + radius * 0.35f, -half + radius, half - radius, half - radius * 0.35f, half };

		// ---- Drawn textures ----

		public static Material Floor(InteriorLook look, float width, float depth)
		{
			var texture = Draw("Floor-" + look.FloorKind + "-" + ColorUtility.ToHtmlStringRGB(look.Floor), (x, y, random) => FloorPixel(look, x, y));
			return Textured("Floor-" + (look.Id == "" ? "bare" : look.Id), texture, new Vector2(width / 4f, depth / 4f), look.FloorKind == FloorKind.Terrazzo ? 0.42f : 0.25f);
		}

		public static Material Bricks(InteriorLook look, float width, float height)
		{
			var texture = Draw("Bricks", (x, y, random) =>
			{
				const int brickHeight = 32, brickWidth = 85;
				var row = y / brickHeight;
				var along = (x + (row % 2) * brickWidth / 2) % 512;
				if (y % brickHeight < 3 || along % brickWidth < 3) return look.WallSecond;
				return look.Wall * (0.88f + 0.2f * Hash(along / brickWidth, row));
			});
			return Textured("Bricks", texture, new Vector2(width / 2.2f, height / 2.2f), 0.08f);
		}

		static Color FloorPixel(InteriorLook look, int x, int y)
		{
			switch (look.FloorKind)
			{
				case FloorKind.Planks:
				{
					const int plank = 64;
					var row = y / plank;
					var along = (x + row * 197) % 512;
					if (y % plank < 2 || along % 256 < 2) return look.FloorSecond * 0.72f;
					var grain = 0.035f * Mathf.Sin(y * 0.9f + 3f * Mathf.Sin(along * 0.02f + row));
					return Color.Lerp(look.Floor, look.FloorSecond, Hash(along / 256, row)) * (1f + grain);
				}
				case FloorKind.Tiles:
				{
					const int tile = 128;
					if (x % tile < 3 || y % tile < 3) return look.FloorSecond * 0.75f;
					return Color.Lerp(look.Floor, look.FloorSecond, Hash(x / tile, y / tile));
				}
				case FloorKind.Terrazzo:
				{
					const int cell = 26;
					// The nearest chip in this cell and the ones around it; the cells wrap, so the texture repeats without a seam.
					for (var j = -1; j <= 1; j++)
						for (var i = -1; i <= 1; i++)
						{
							const int cells = 512 / cell + 1;
							int cx = x / cell + i, cy = y / cell + j;
							int wx = (cx + cells) % cells, wy = (cy + cells) % cells;
							var chipX = (cx + 0.2f + 0.6f * Hash(wx, wy)) * cell;
							var chipY = (cy + 0.2f + 0.6f * Hash(wy + 31, wx)) * cell;
							var size = 2f + 5f * Hash(wx + 7, wy + 13);
							if ((x - chipX) * (x - chipX) + (y - chipY) * (y - chipY) > size * size) continue;
							var pick = Hash(wx + 3, wy + 5);
							return pick < 0.4f ? look.FloorSecond : pick < 0.7f ? Palette.Leaf * 1.2f : Palette.Muted;
						}
					return look.Floor;
				}
				default: return Color.Lerp(look.Floor, look.FloorSecond, Mathf.PerlinNoise(x * 0.03f, y * 0.03f));
			}
		}

		static float Hash(int x, int y)
		{
			unchecked
			{
				var h = (uint)(x * 374761393 + y * 668265263);
				h = (h ^ (h >> 13)) * 1274126177u;
				return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
			}
		}

		static Texture2D Draw(string name, System.Func<int, int, System.Random, Color> pixel)
		{
			GrayboxBuilder.EnsureFolder(Folder + "/Textures");
			var path = Folder + "/Textures/" + name + ".png";
			var texture = new Texture2D(512, 512, TextureFormat.RGB24, false);
			var random = new System.Random(1);
			for (var y = 0; y < 512; y++)
				for (var x = 0; x < 512; x++) texture.SetPixel(x, y, pixel(x, y, random));
			File.WriteAllBytes(path, texture.EncodeToPNG());
			Object.DestroyImmediate(texture);
			AssetDatabase.ImportAsset(path);
			return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
		}

		static Material Textured(string name, Texture2D texture, Vector2 tiling, float smoothness)
		{
			var material = GrayboxBuilder.Mat(name, new Color(1f, 1f, 1f), MaterialFolder, smoothness);
			material.SetTexture("_BaseMap", texture);
			material.SetTextureScale("_BaseMap", tiling);
			return material;
		}
	}
}
