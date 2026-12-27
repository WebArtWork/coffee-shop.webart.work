using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The real scene, played through its own buttons, with its own save folder and clock.</summary>
	public sealed class GameTests
	{
		const long Minute = 60_000;
		string _directory;
		long _now;
		CoffeeShopGame _game;

		[SetUp]
		public void SetUp()
		{
			_directory = Path.Combine(Application.temporaryCachePath, "coffee-shop-tests-" + Guid.NewGuid().ToString("N"));
			_now = 1_800_000_000_000;
			CoffeeShopGame.SaveDirectory = _directory;
			CoffeeShopGame.Now = () => _now;
			Say.Fixed = Language.English;
		}

		[TearDown]
		public void TearDown()
		{
			if (_game != null) UnityEngine.Object.DestroyImmediate(_game.gameObject);
			CoffeeShopGame.SaveDirectory = null;
			Say.Fixed = null;
			Say.Use(Language.English);
			CoffeeShopGame.Now = CoffeeShopGame.RealNow;
			if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
		}

		IEnumerator Load()
		{
			yield return SceneManager.LoadSceneAsync("Main");
			_game = UnityEngine.Object.FindAnyObjectByType<CoffeeShopGame>();
			yield return null;
			yield return null;
		}

		static Button Find(string name)
		{
			foreach (var button in UnityEngine.Object.FindObjectsByType<Button>())
				if (button.name == name) return button;
			return null;
		}

		static IEnumerator Press(string name)
		{
			var button = Find(name);
			Assert.IsNotNull(button, "No button: " + name);
			Assert.IsTrue(button.interactable, "Cannot press: " + name);
			button.onClick.Invoke();
			yield return null;
			yield return null;
		}

		IEnumerator StartBusiness()
		{
			yield return Press("Choose an interior");
			yield return Press("Use " + InteriorIds.Cozy);
			yield return Press("Buy the till system");
			yield return Press("Buy " + SoftwareIds.Pos);
			_game.OpenShop();
			yield return null;
		}

		[UnityTest]
		public IEnumerator FirstSteps_OpenAShopThatServesPeople()
		{
			yield return Load();
			yield return StartBusiness();
			Assert.IsTrue(_game.Business.State.Open);
			yield return Press("Hire your first barista");
			var candidate = _game.Business.Candidates(RoleIds.Barista)[0];
			yield return Press("Hire " + candidate.Id);
			Assert.AreEqual(1, _game.Business.Count(RoleIds.Barista));

			for (var i = 0; i < 200; i++)
			{
				_now += 1000;
				yield return null;
			}
			Assert.Greater(_game.Business.State.Total.Served, 0);
		}

		[UnityTest]
		public IEnumerator ClosedGame_CalculatesTheTimeAwayWhenItOpens()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Save();
			var cash = _game.Business.State.Cash;
			UnityEngine.Object.DestroyImmediate(_game.gameObject);

			_now += 8 * 60 * Minute;
			yield return Load();
			var state = _game.Business.State;
			Assert.AreEqual(_now, state.CalculatedToMs);
			Assert.Greater(state.Total.Served, 100);
			Assert.AreNotEqual(cash, state.Cash);
			Assert.IsNotNull(Find("Back to work"), "The report is on the screen");
			yield return Press("Back to work");
			Assert.IsNull(Find("Back to work"));
		}

		[UnityTest]
		public IEnumerator EveryPlace_OpensInEveryInterior()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				Assert.AreEqual(interior.Id, _game.Business.State.InteriorId);
				foreach (GameScreens.Place place in Enum.GetValues(typeof(GameScreens.Place)))
				{
					screens.Open(place);
					yield return null;
				}
			}
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>Nothing on the screen or on the signs may stay English or be cut off. These words are the same in every language.</summary>
		static void AssertUkrainian(string where)
		{
			var texts = new System.Collections.Generic.List<string>();
			foreach (var label in UnityEngine.Object.FindObjectsByType<Text>())
			{
				texts.Add(label.text);
				var drawn = label.cachedTextGenerator;
				if (label.isActiveAndEnabled && drawn.characterCount > 0 && label.text.Length > 0)
					Assert.GreaterOrEqual(drawn.characterCountVisible, label.text.Length, where + " cuts off: " + label.text);
			}
			foreach (var sign in UnityEngine.Object.FindObjectsByType<TextMesh>()) texts.Add(sign.text);
			foreach (var text in texts)
			{
				var rest = System.Text.RegularExpressions.Regex.Replace(text, "Language|POS|EduDB|edudb\\.webart\\.work|W A S D|^X$", "");
				Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(rest, "[A-Za-z]"), where + " still shows: " + text);
			}
		}

		[UnityTest]
		public IEnumerator Ukrainian_LeavesNoEnglishOnTheScreen()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			AssertUkrainian("Welcome");
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			foreach (var software in Catalog.SoftwareList) _game.BuySoftware(software.Id);
			foreach (var role in Catalog.Roles) _game.Hire(_game.Business.Candidates(role.Id)[0]);
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				foreach (GameScreens.Place place in Enum.GetValues(typeof(GameScreens.Place)))
				{
					screens.Open(place);
					yield return new WaitForSecondsRealtime(0.3f);
					AssertUkrainian(interior.Id + ", " + place);
				}
			}
			screens.Open(GameScreens.Place.Team);
			foreach (var role in Catalog.Roles)
			{
				yield return Press("Role " + role.Id);
				AssertUkrainian(role.Id);
			}
			_now += 8 * 60 * Minute;
			yield return null;
			yield return null;
			AssertUkrainian("Away report");
		}

		[UnityTest]
		public IEnumerator Language_ChangesAtOnceAndBack()
		{
			yield return Load();
			yield return StartBusiness();
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Menu);
			yield return null;
			// Not through the button: that would remember the choice on the developer's computer.
			Say.Use(Language.Ukrainian);
			screens.Open(GameScreens.Place.Menu);
			yield return new WaitForSecondsRealtime(0.3f);
			Assert.AreEqual("Меню", Find("Menu").GetComponentInChildren<Text>().text);
			Say.Use(Language.English);
			screens.Open(GameScreens.Place.Menu);
			yield return null;
			Assert.AreEqual("Menu", Find("Menu").GetComponentInChildren<Text>().text);
			Assert.IsNotNull(Find("Language / Мова: English"));
		}
	}
}
