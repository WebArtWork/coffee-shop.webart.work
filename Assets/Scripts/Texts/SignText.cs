using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>A sign in the shop that follows the language. The menu board has a drink and its price in each line.</summary>
	[RequireComponent(typeof(TextMesh))]
	public sealed class SignText : MonoBehaviour
	{
		const string Gap = "   ";
		[TextArea] public string English;

		void OnEnable()
		{
			Say.Changed += Show;
			Show();
		}

		void OnDisable() => Say.Changed -= Show;

		void Show()
		{
			var lines = Say.It(English).Split('\n');
			for (var i = 0; i < lines.Length; i++)
			{
				var gap = lines[i].IndexOf(Gap, System.StringComparison.Ordinal);
				if (gap > 0) lines[i] = Say.It(lines[i].Substring(0, gap)) + lines[i].Substring(gap);
			}
			GetComponent<TextMesh>().text = string.Join("\n", lines);
		}
	}
}
