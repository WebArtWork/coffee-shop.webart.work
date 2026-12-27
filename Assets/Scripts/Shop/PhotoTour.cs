#if COFFEE_TOUR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Takes pictures of the whole game by itself, for checking the look and for the website. Exists only in the player made
	/// by Coffee Shop > Build Photo Tour: <c>CoffeeShopTour.exe -shots folder [-ukrainian] [-roles] [-from number]</c>. It has its own save and clock.
	/// </summary>
	public sealed class PhotoTour : MonoBehaviour
	{
		static string _folder;
		static long _start;
		static float _speed = 1f;
		static double _time;
		CoffeeShopGame _game;
		GameScreens _screens;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		static void Begin()
		{
			var args = Environment.GetCommandLineArgs();
			var at = Array.IndexOf(args, "-shots");
			_folder = at >= 0 ? args[at + 1] : Path.Combine(Application.temporaryCachePath, "shots");
			Directory.CreateDirectory(_folder);
			var save = Path.Combine(Application.temporaryCachePath, "tour-" + Guid.NewGuid().ToString("N"));
			Say.Fixed = Array.IndexOf(args, "-ukrainian") >= 0 ? Language.Ukrainian : Language.English;
			_start = CoffeeShopGame.RealNow();
			CoffeeShopGame.SaveDirectory = save;
			CoffeeShopGame.Now = () => _start + (long)(_time * 1000);
			var tour = new GameObject("PhotoTour").AddComponent<PhotoTour>();
			DontDestroyOnLoad(tour.gameObject);
		}

		void Update() => _time += Time.unscaledDeltaTime * _speed;

		IEnumerator Shot(string name, float wait = 0.6f)
		{
			yield return new WaitForSecondsRealtime(wait);
			ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
			yield return null;
			yield return null;
		}

		void CloseMessage()
		{
			foreach (var button in FindObjectsByType<UnityEngine.UI.Button>())
				if (button.transform.parent != null && button.transform.parent.name == "Card") { button.onClick.Invoke(); return; }
		}

		/// <summary>Watches the shop at a higher speed until the clock shows this hour.</summary>
		IEnumerator Until(double hour)
		{
			_speed = 40f;
			var limit = Time.unscaledTime + 90f;
			while (Time.unscaledTime < limit && (_game.Business.IsNight || Math.Abs(_game.Business.ClockHours - hour) > 0.2)) yield return null;
			_speed = 1f;
		}

		/// <summary>Only the shifts: a picture of every step of every role, in the first person view.</summary>
		IEnumerator Roles()
		{
			CloseMessage();
			_game.Business.State.Cash = 400000;
			_game.BuySoftware(SoftwareIds.Pos);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			_screens.Open(GameScreens.Place.Work);
			yield return Shot("00-roles");
			var number = 0;
			// "-from 6" begins with the sixth role.
			var arguments = Environment.GetCommandLineArgs();
			var from = Array.IndexOf(arguments, "-from");
			var first = from >= 0 && from + 1 < arguments.Length ? int.Parse(arguments[from + 1]) : 1;
			foreach (var role in Catalog.Roles)
			{
				if (++number < first) continue;
				_game.Business.State.Cash = 400000;
				_game.UseInterior(Catalog.Interiors[(number - 1) % 3].Id);
				_game.StartShift(role.Id);
				var play = _game.Play;
				yield return Shot(number + "-" + role.Id + "-start", 0.3f);
				var step = 0;
				var watched = 0;
				JobStep last = null;
				while (play.Playing && play.Job.Done == 0)
				{
					if (play.Job.Step == null)
					{
						yield return null;
						continue;
					}
					if (play.Job.Showing)
					{
						// Watch the colleague from where the shift begins.
						play.LookAt(play.Mentor.Place + Vector3.up * 1.2f);
						if (last != play.Job.Step && watched < 3)
						{
							last = play.Job.Step;
							yield return Shot(number + "-" + role.Id + "-0-shown-" + ++watched, 1.6f);
						}
						yield return null;
						continue;
					}
					var target = play.NextSpot();
					if (target != null) play.GoTo(target, play.Job.Step.Kind == StepKind.Photo);
					var at = play.Job.Step;
					var name = number + "-" + role.Id + "-" + ++step + "-" + at.Kind;
					yield return Shot(name, step == 1 ? 2.5f : 0.6f);
					if (step == 1)
					{
						play.LookAt(play.Mentor.Place + Vector3.up * 1.2f);
						yield return Shot(name + "-colleague", 0.2f);
						if (target != null) play.GoTo(target, at.Kind == StepKind.Photo);
					}
					while (play.Playing && play.Job.Step == at)
					{
						if (at.Kind == StepKind.Ask && play.Job.Asking) yield return Shot(name + "-open", 0.1f);
						AutoWorker.Work(play);
						if (play.Playing && play.Job.Running && play.Job.Progress > 0.3 && play.Job.Progress < 0.32) yield return Shot(name + "-needle", 0f);
						yield return null;
					}
				}
				yield return Shot(number + "-" + role.Id + "-end", 0.2f);
				if (number <= 2)
				{
					// The same work later: checked, then alone.
					foreach (var skill in Learning.Of(role.Id)) _game.Business.State.Learned[skill.Id] = skill.Needed / 2;
					yield return Next(play);
					yield return Shot(number + "-" + role.Id + "-later-checked", 2f);
					foreach (var skill in Learning.Of(role.Id)) _game.Business.State.Learned[skill.Id] = skill.Needed;
					while (play.Job.Step != null)
					{
						AutoWorker.Work(play);
						yield return null;
					}
					yield return Next(play);
					yield return Shot(number + "-" + role.Id + "-later-alone", 0.5f);
				}
				_game.EndShift();
				yield return null;
				if (number == 1) yield return Shot("9-summary", 0.2f);
				CloseMessage();
			}
			yield return Shot("9-above", 0.5f);
			Debug.Log("[CoffeeShop] Tour finished, " + Mathf.RoundToInt(1f / Time.smoothDeltaTime) + " fps");
			Application.Quit();
		}

		static IEnumerator Next(RolePlay play)
		{
			while (play.Playing && play.Job.Step == null) yield return null;
			if (play.NextSpot() != null) play.GoTo(play.NextSpot());
		}

		IEnumerator Start()
		{
			yield return null;
			_game = FindAnyObjectByType<CoffeeShopGame>();
			_screens = FindAnyObjectByType<GameScreens>();
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-roles") >= 0)
			{
				yield return Roles();
				yield break;
			}
			yield return Shot("01-welcome", 1.5f);
			CloseMessage();
			yield return Shot("02-interior-panel");
			_screens.Open(GameScreens.Place.None);
			yield return Shot("03-empty-room");
			_game.Business.State.Cash = 400000;
			_game.UseInterior(InteriorIds.Cozy);
			_screens.Open(GameScreens.Place.Software);
			yield return Shot("04-software");
			foreach (var software in Catalog.SoftwareList) _game.BuySoftware(software.Id);
			_screens.Open(GameScreens.Place.None);
			yield return Shot("05-cozy-closed");
			_game.OpenShop();
			yield return new WaitForSecondsRealtime(12f);
			yield return Shot("06-cozy-alone");
			foreach (var role in Catalog.Roles)
				for (var i = 0; i < role.Limit; i++) _game.Hire(_game.Business.Candidates(role.Id).First());
			_screens.Open(GameScreens.Place.Team);
			yield return Shot("07-team");
			_screens.Open(GameScreens.Place.Shop);
			yield return Shot("08-shop-panel");
			_screens.Open(GameScreens.Place.None);
			yield return Until(12);
			yield return new WaitForSecondsRealtime(8f);
			yield return Shot("09-cozy-busy");
			foreach (var id in new[] { InteriorIds.Loft, InteriorIds.Garden })
			{
				_game.Business.State.Cash = 400000;
				_game.UseInterior(id);
				yield return new WaitForSecondsRealtime(12f);
				yield return Shot("10-" + id);
			}
			yield return Until(19.4);
			yield return new WaitForSecondsRealtime(4f);
			yield return Shot("11-evening");
			var canvas = _screens.GetComponentInChildren<Canvas>();
			_game.Business.State.Cash = 400000;
			_game.Business.State.Rating = 4.8;
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				yield return Until(12);
				yield return new WaitForSecondsRealtime(9f);
				canvas.enabled = false;
				yield return Shot("20-clean-" + interior.Id, 0.1f);
				canvas.enabled = true;
			}
			_time += 8 * 3600;
			yield return Shot("12-away", 1f);
			CloseMessage();
			_screens.Open(GameScreens.Place.Reports);
			yield return Shot("13-reports");
			_screens.Open(GameScreens.Place.Menu);
			yield return Shot("14-menu");
			_screens.Open(GameScreens.Place.None);
			yield return new WaitForSecondsRealtime(3f);
			yield return Shot("15-end");
			Debug.Log("[CoffeeShop] Tour finished, " + Mathf.RoundToInt(1f / Time.smoothDeltaTime) + " fps");
			Application.Quit();
		}
	}
}
#endif
