using System;
using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Places in the shop where work is done. The scene has a <see cref="WorkSpot"/> for each.</summary>
	public enum Spot
	{
		Cups, Grinder, Machine, Steamer, Kettle, HandOver, Till, Display,
		Flour, Eggs, Butter, Sugar, Bowl, Oven,
		Beans, Milk, CupStock,
		AccountantDesk, MarketingDesk, PurchasingDesk,
		Cleaning, ShiftBoard, Guest, Stain, Table, Sign,
	}

	/// <summary>What the player holds.</summary>
	public enum Item { None, Cup, Coffee, Dessert, Mop, Phone, Papers, Bowl }

	public enum StepKind
	{
		/// <summary>One press.</summary>
		Do,
		/// <summary>Press to start, press again while the needle is in the green part.</summary>
		Timing,
		/// <summary>Keep pressing until it is done.</summary>
		Hold,
		/// <summary>Choose the right answer.</summary>
		Ask,
		/// <summary>Count out money.</summary>
		Change,
		/// <summary>Look at it through the camera and press.</summary>
		Photo,
		/// <summary>Put in the right number of each ingredient.</summary>
		Recipe,
	}

	public sealed class Question
	{
		public string Title;
		public string Text;
		public string[] Options = new string[0];
		public int Right;
		/// <summary>Shown after a wrong answer.</summary>
		public string Why;
	}

	/// <summary>One thing to do. Texts are already in the player's language.</summary>
	public sealed class JobStep
	{
		public StepKind Kind;
		public Spot Spot;
		/// <summary>Which one, where the shop has several (stains, tables, places of guests).</summary>
		public int Index;
		/// <summary>The line in the list of steps.</summary>
		public string Text;
		/// <summary>What a colleague says about it: how it is done.</summary>
		public string Tip;
		public double Seconds = 2.5;
		public double From, To;
		public Question Question;
		/// <summary>Hryvnias to give back.</summary>
		public int Change;
		public (Spot Spot, int Count)[] Recipe;
		/// <summary>In the hand while this step waits to be done.</summary>
		public Item Hand;
		public ShopSound Sound = ShopSound.Click;
	}

	/// <summary>
	/// The work of one role: plans a task as a list of steps and judges how well each was done. Plain C# without scene
	/// objects, so every role can be played in a test. What a finished task brings is decided by <see cref="Business"/>.
	/// </summary>
	public abstract class RoleJob
	{
		public const double WrongAnswer = 0.2;

		protected readonly Business Business;
		protected readonly Random Random;
		readonly List<JobStep> _steps = new List<JobStep>();
		readonly Dictionary<Spot, int> _bowl = new Dictionary<Spot, int>();
		double _sum;
		int _marks;
		double _rest;

		protected RoleJob(Business business, int seed)
		{
			Business = business;
			Random = new Random(seed);
		}

		public IReadOnlyList<JobStep> Steps => _steps;
		public int At { get; private set; }
		public JobStep Step => At < _steps.Count ? _steps[At] : null;
		/// <summary>What this task is about: the guest's words, the recipe.</summary>
		public string Note { get; protected set; } = "";
		/// <summary>What the player learns with this task.</summary>
		public Skill Skill { get; protected set; }
		public Help Help { get; private set; }
		/// <summary>There is a colleague in the scene who can show the first task.</summary>
		public bool CanBeShown;
		/// <summary>A colleague does this task now and the player watches.</summary>
		public bool Showing { get; private set; }
		/// <summary>Why there is nothing to do now.</summary>
		public string Waiting { get; protected set; } = "";
		/// <summary>The needle or the hold bar, 0 to 1.</summary>
		public double Progress { get; private set; }
		/// <summary>The needle moves: the next press stops it.</summary>
		public bool Running { get; private set; }
		/// <summary>A question or the change is open on the screen.</summary>
		public bool Asking { get; private set; }
		/// <summary>Money counted out so far.</summary>
		public int Paid { get; private set; }
		public int Done { get; private set; }
		public double AverageQuality => Done == 0 ? 0 : _rest / Done;

		/// <summary>A step was judged, 0 to 1, with a word about it (may be null).</summary>
		public event Action<double, string> Marked;
		public event Action<JobStep> StepDone;
		public event Action<WorkResult> Finished;

		/// <summary>Plans the next task, or leaves the list empty and says in <see cref="Waiting"/> what it waits for.</summary>
		protected abstract void Plan();
		/// <summary>The task lost its sense, for example the guest went home at closing time.</summary>
		protected virtual bool Lost => false;

		protected JobStep Add(StepKind kind, Spot spot, string text, Item hand = Item.None, ShopSound sound = ShopSound.Click)
		{
			var step = new JobStep { Kind = kind, Spot = spot, Text = text, Hand = hand, Sound = sound };
			_steps.Add(step);
			return step;
		}

		protected JobStep Timing(Spot spot, string text, double from, double to, double seconds, Item hand, ShopSound sound)
		{
			var step = Add(StepKind.Timing, spot, text, hand, sound);
			// The green part is never at quite the same place.
			var shift = (Random.NextDouble() - 0.5) * 0.12;
			step.From = from + shift;
			step.To = to + shift;
			step.Seconds = seconds;
			return step;
		}

		/// <summary>A question whose first option is the right one; they are shown in another order.</summary>
		protected JobStep Ask(Spot spot, string text, string title, string question, string why, Item hand, params string[] rightFirst)
		{
			var step = Add(StepKind.Ask, spot, text, hand);
			var options = new List<string>(rightFirst);
			for (var i = options.Count - 1; i > 0; i--)
			{
				var j = Random.Next(i + 1);
				(options[i], options[j]) = (options[j], options[i]);
			}
			step.Question = new Question { Title = title, Text = question, Options = options.ToArray(), Right = options.IndexOf(rightFirst[0]), Why = why };
			return step;
		}

		protected T Pick<T>(IReadOnlyList<T> list) => list[Random.Next(list.Count)];

		// ---- What the player does ----

		public void Update(double seconds)
		{
			if (_steps.Count > 0 && Lost) Clear();
			if (_steps.Count == 0)
			{
				Plan();
				if (_steps.Count == 0) return;
				Help = Skill == null ? Help.Tell : Business.HelpWith(Skill);
				Showing = CanBeShown && !Business.WasShown(Business.ShiftRole);
				return;
			}
			if (!Running) return;
			Progress += seconds / Step.Seconds;
			if (Progress >= 1) Stop();
		}

		/// <summary>True when something can be done at this place now.</summary>
		public bool Uses(Spot spot, int index)
		{
			var step = Step;
			if (step == null) return false;
			if (step.Kind != StepKind.Recipe) return step.Spot == spot && step.Index == index;
			foreach (var part in step.Recipe)
				if (part.Spot == spot) return true;
			return false;
		}

		/// <summary>A press at a place. <paramref name="aim"/> is how well the camera points at it, for a photo.</summary>
		public void Press(Spot spot, double aim = 1)
		{
			var step = Step;
			if (step == null || Asking) return;
			if (Running)
			{
				Stop();
				return;
			}
			switch (step.Kind)
			{
				case StepKind.Do: Next(); break;
				case StepKind.Timing: Running = true; Progress = 0; break;
				case StepKind.Photo: Mark(aim, aim > 0.8 ? "Great photo!" : aim > 0.5 ? "Good photo" : "A bit off centre"); Next(); break;
				case StepKind.Ask: Asking = true; break;
				case StepKind.Change: Asking = true; Paid = 0; break;
				case StepKind.Recipe: Put(spot); break;
			}
		}

		public void Hold(double seconds)
		{
			var step = Step;
			if (step == null || step.Kind != StepKind.Hold) return;
			Progress += seconds / step.Seconds;
			if (Progress >= 1) Next();
		}

		/// <summary>The colleague gives the right answer; nothing opens on the player's screen.</summary>
		public void ShowAnswer()
		{
			if (Showing && Step != null) Next();
		}

		/// <summary>The player has seen enough and goes on with this task.</summary>
		public void TakeOver()
		{
			if (!Showing) return;
			Showing = false;
			Running = false;
			Progress = 0;
			Business.MarkShown(Business.ShiftRole);
		}

		void Stop()
		{
			var step = Step;
			var off = Progress < step.From ? step.From - Progress : Progress > step.To ? Progress - step.To : 0;
			var quality = Math.Max(0, 1 - off * 4);
			Mark(quality, off <= 0 ? "Perfect!" : Progress < step.From ? "Too early" : "Too late");
			Next();
		}

		public void Answer(int option)
		{
			var step = Step;
			if (!Asking || step.Kind != StepKind.Ask) return;
			var right = option == step.Question.Right;
			Mark(right ? 1 : WrongAnswer, right ? "Right!" : step.Question.Why ?? Say.It("No: {0}", step.Question.Options[step.Question.Right]));
			OnAnswer(right);
			Next();
		}

		/// <summary>The guest hears the answer before the next step.</summary>
		protected virtual void OnAnswer(bool right) { }

		/// <summary>Puts a note or a coin on the counter; 0 takes everything back.</summary>
		public void Pay(int money) => Paid = money == 0 ? 0 : Paid + money;

		public void GiveChange()
		{
			var step = Step;
			if (!Asking || step.Kind != StepKind.Change) return;
			Mark(Paid == step.Change ? 1 : WrongAnswer, Paid == step.Change ? "Right!" : Say.It("The change was {0}", UiKit.Money(step.Change)));
			Next();
		}

		void Put(Spot spot)
		{
			_bowl.TryGetValue(spot, out var count);
			_bowl[spot] = ++count;
			var missing = false;
			foreach (var part in Step.Recipe)
			{
				_bowl.TryGetValue(part.Spot, out var has);
				if (has < part.Count) missing = true;
				if (part.Spot == spot && count > part.Count) Mark(0, "Too much!");
			}
			if (missing) return;
			Mark(1, "The dough has everything");
			Next();
		}

		public int InBowl(Spot spot) => _bowl.TryGetValue(spot, out var count) ? count : 0;

		void Mark(double quality, string word)
		{
			_sum += quality;
			_marks++;
			Marked?.Invoke(quality, word);
		}

		void Next()
		{
			var step = Step;
			Running = Asking = false;
			Progress = 0;
			At++;
			StepDone?.Invoke(step);
			if (At < _steps.Count) return;

			var quality = _marks == 0 ? 1 : _sum / _marks;
			var skill = Skill;
			var shown = Showing;
			Clear();
			var result = shown ? Business.FinishShowing() : Business.FinishWork(quality, skill);
			if (result == null) return;
			if (!shown)
			{
				Done++;
				_rest += quality;
			}
			Finished?.Invoke(result);
		}

		void Clear()
		{
			_steps.Clear();
			_bowl.Clear();
			At = 0;
			_sum = 0;
			_marks = 0;
			Progress = 0;
			Paid = 0;
			Running = Asking = Showing = false;
			Note = "";
			Skill = null;
		}
	}
}
