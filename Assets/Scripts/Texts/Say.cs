using System;
using System.Collections.Generic;
using ITKamianets.Engine.Core;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	public enum Language { English, Ukrainian }

	/// <summary>
	/// The language of the game. The English text is the key, so code reads as plain English and a missing translation shows
	/// English instead of nothing. <see cref="UiKit"/> translates every text it draws; use this class for texts with numbers.
	/// </summary>
	public static class Say
	{
		const string Key = "coffee-shop.language";

		public static Language Language { get; private set; }

		/// <summary>The signs in the shop listen to this; the screens are drawn again by the game.</summary>
		public static event Action Changed;

		/// <summary>Set before the scene loads to start in this language whatever the player chose (tests, photo tour).</summary>
		public static Language? Fixed;

		/// <summary>The language chosen before, or the one of the device on the first start.</summary>
		public static void Load()
		{
			if (Fixed.HasValue)
			{
				Use(Fixed.Value);
				return;
			}
			var system = Application.systemLanguage == SystemLanguage.Ukrainian ? Language.Ukrainian : Language.English;
			Use(EngineStorage.Current.GetInt(Key, (int)system) == (int)Language.Ukrainian ? Language.Ukrainian : Language.English);
		}

		/// <summary>The player's choice: used now and remembered.</summary>
		public static void Choose(Language language)
		{
			EngineStorage.Current.SetInt(Key, (int)language);
			EngineStorage.Current.Save();
			Use(language);
		}

		public static void Use(Language language)
		{
			Language = language;
			Changed?.Invoke();
		}

		public static string It(string english) =>
			Language == Language.Ukrainian && !string.IsNullOrEmpty(english) && Ukrainian.Texts.TryGetValue(english, out var text) ? text : english;

		/// <summary>A text with places for values: <c>Say.It("Day {0}", 4)</c>.</summary>
		public static string It(string english, params object[] values) => string.Format(It(english), values);

		static string LastNumber(string text)
		{
			var all = System.Text.RegularExpressions.Regex.Matches(text, "\\d+");
			return all.Count > 0 ? all[all.Count - 1].Value : "";
		}

		/// <summary>Why the shop closed by itself. The save keeps the English sentence, so only its day is taken from it.</summary>
		public static string Reason(string saved)
		{
			if (saved == null) return null;
			var day = "";
			foreach (var letter in saved)
			{
				if (char.IsDigit(letter)) day += letter;
				else if (day.Length > 0) break;
			}
			if (day.Length == 0) return It(saved);
			if (saved == string.Format(Business.NothingToSellAt, day)) return It(Business.NothingToSellAt, day);
			// The rent sentence has a number of its own before the day.
			return saved == string.Format(Business.NoRent, LastNumber(saved)) ? It(Business.NoRent, LastNumber(saved)) : It(Business.OutOfMoney, day);
		}
	}
}
