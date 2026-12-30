using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The models outside the shop have a real size, stand on the ground and stay light enough for a phone.</summary>
	public sealed class StreetModelTests
	{
		const string Folder = "Assets/Models/Street/";

		[TestCase("block-of-flats", 12f, 9.1f, 7.3f, 3000)]
		[TestCase("car", 2.1f, 1.9f, 3.8f, 3000)]
		[TestCase("street-lamp", 0.6f, 3.3f, 0.6f, 1000)]
		public void Model_HasItsSizeAndIsLight(string id, float width, float height, float depth, int triangles)
		{
			var mesh = AssetDatabase.LoadAllAssetsAtPath(Folder + id + ".glb").OfType<Mesh>().Single();
			Assert.That(mesh.bounds.size.x, Is.EqualTo(width).Within(0.1f));
			Assert.That(mesh.bounds.size.y, Is.EqualTo(height).Within(0.1f));
			Assert.That(mesh.bounds.size.z, Is.EqualTo(depth).Within(0.1f));
			Assert.That(mesh.bounds.min.y, Is.EqualTo(0f).Within(0.01f), "stands on the ground");
			Assert.That(mesh.triangles.Length / 3, Is.LessThanOrEqualTo(triangles));
		}

		[Test]
		public void Pictures_AreSmall()
		{
			var pictures = Directory.GetFiles(Folder, "*.jpg");
			Assert.That(pictures, Is.Not.Empty);
			foreach (var path in pictures)
			{
				var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
				Assert.That(Mathf.Max(picture.width, picture.height), Is.LessThanOrEqualTo(1024), path);
			}
		}
	}
}
