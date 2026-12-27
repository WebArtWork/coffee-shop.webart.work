#if UNITY_EDITOR || COFFEE_TOUR
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Plays a shift by itself, through the same places and presses as a player. For tests and the photo tour only.</summary>
	public static class AutoWorker
	{
		/// <summary>Call once per frame.</summary>
		public static void Work(RolePlay play)
		{
			var job = play.Job;
			var step = job?.Step;
			if (step == null) return;
			if (job.Asking)
			{
				if (step.Kind == StepKind.Ask) job.Answer(step.Question.Right);
				else if (job.Paid == step.Change) job.GiveChange();
				else
				{
					foreach (var money in CashierJob.Money)
					{
						if (money > step.Change - job.Paid) continue;
						job.Pay(money);
						break;
					}
				}
				return;
			}
			if (job.Running)
			{
				if (job.Progress >= (step.From + step.To) / 2) play.Act();
				return;
			}
			var target = Target(play);
			if (target == null) return;
			if (play.Focus != target) play.GoTo(target, step.Kind == StepKind.Photo);
			else if (step.Kind == StepKind.Hold) play.HoldNow();
			else play.Act();
		}

		public static WorkSpot Target(RolePlay play)
		{
			var job = play.Job;
			foreach (var spot in play.Targets())
			{
				if (job.Step.Kind != StepKind.Recipe) return spot;
				foreach (var part in job.Step.Recipe)
					if (part.Spot == spot.Id && job.InBowl(spot.Id) < part.Count) return spot;
			}
			return null;
		}
	}
}
#endif
