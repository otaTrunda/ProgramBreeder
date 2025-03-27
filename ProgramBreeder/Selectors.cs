using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProgramBreeder
{
	abstract class Selector<T>
	{
		protected static Random r => Program.r;
		public abstract EvaluatedEntity<T> select(List<EvaluatedEntity<T>> candidates);
	}

	class RouletteSelector<T> : Selector<T>
	{
		public override EvaluatedEntity<T> select(List<EvaluatedEntity<T>> candidates)
		{
			return selectStatic(candidates);
		}

		public static EvaluatedEntity<T> selectStatic(List<EvaluatedEntity<T>> candidates)
		{
			double totalSum = candidates.Sum(c => c.value.toDouble());
			if (totalSum == 0)
			{
				return candidates[r.Next(candidates.Count)];
			}

			double randomVal = r.NextDouble() * totalSum;

			int rouletteIndex = 0;
			foreach (var cummulativeSum in getCummulativeSums(candidates))
			{
				if (randomVal < cummulativeSum)
					return candidates[rouletteIndex];
				rouletteIndex++;
			}
			throw new Exception();
		}

		protected static IEnumerable<double> getCummulativeSums(List<EvaluatedEntity<T>> candidates)
		{
			double sum = 0;
			foreach (var item in candidates)
			{
				sum += item.value.toDouble();
				yield return sum;
			}
		}
	}

	class TournamentSelector<T> : Selector<T>
	{
		int tournamentSize = 5;
		public override EvaluatedEntity<T> select(List<EvaluatedEntity<T>> candidates)
		{
			EvaluatedEntity<T> best = candidates[r.Next(candidates.Count)];
			for (int i = 1; i < tournamentSize; i++)
			{
				EvaluatedEntity<T> candidate = candidates[r.Next(candidates.Count)];
				if (candidate.value.toDouble() > best.value.toDouble())
					best = candidate;
			}
			return best;
		}

		public TournamentSelector(int tournamentSize = 5)
		{
			this.tournamentSize = tournamentSize;
		}
	}

	/// <summary>
	/// Selects an action / function from several candidates based on given probabilities. Returns output of the selected action. Does not invoke other actions in the list.
	/// </summary>
	class ActionSelector
	{
		public static T Select<T>(List<(Func<T>, double)> options)
		{
			var selected = RouletteSelector<Func<T>>.selectStatic(options.Select(q => new EvaluatedEntity<Func<T>>(q.Item1, new Evaluation0(q.Item2))).ToList());
			return selected.item.Invoke();
		}
	}
}
