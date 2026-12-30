using System.Linq;
using ITKamianets.Engine.Graybox.EditorTools;
using UnityEditor;
using UnityEngine;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>
	/// Real models for the street. Each is a shape without materials (<c>id.glb</c>, in metres, zero on the ground) and a picture with
	/// its colours (<c>id.jpg</c>) in <c>Assets/Models/Street</c>. The full models are in Assetra.
	/// </summary>
	public static class StreetModels
	{
		public const string Folder = "Assets/Models/Street";
		public const string BlockOfFlats = "block-of-flats", Car = "car", StreetLamp = "street-lamp";

		/// <summary>The front of a model looks to the camera, against the z axis, when <paramref name="yaw"/> is 0.</summary>
		/// <param name="colours">The picture, when it is not the one with the name of the model.</param>
		/// <param name="light">0 for a thing that does not shine; otherwise <c>id-light.jpg</c> says which part does.</param>
		public static GameObject Place(Transform parent, string id, string colours = null, float size = 1f, float yaw = 0f, float smoothness = 0.15f, float light = 0f)
		{
			var mesh = AssetDatabase.LoadAllAssetsAtPath(Folder + "/" + id + ".glb").OfType<Mesh>().Single();
			var model = new GameObject("Model " + id, typeof(MeshFilter), typeof(MeshRenderer));
			model.transform.SetParent(parent, false);
			model.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
			model.transform.localScale = Vector3.one * size;
			model.GetComponent<MeshFilter>().sharedMesh = mesh;
			model.GetComponent<MeshRenderer>().sharedMaterial = Material(id, colours ?? id, smoothness, light);
			return model;
		}

		static Material Material(string id, string colours, float smoothness, float light)
		{
			var material = GrayboxBuilder.Mat("Street-" + colours, Color.white, ShapeKit.Folder + "/Materials", smoothness);
			material.SetTexture("_BaseMap", Picture(colours));
			if (light <= 0f) return material;
			material.EnableKeyword("_EMISSION");
			material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
			material.SetTexture("_EmissionMap", Picture(id + "-light"));
			material.SetColor("_EmissionColor", Color.white * light);
			return material;
		}

		static Texture2D Picture(string name)
		{
			var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + name + ".jpg");
			if (picture == null) throw new System.IO.FileNotFoundException("No picture for a model of the street", Folder + "/" + name + ".jpg");
			return picture;
		}
	}
}
