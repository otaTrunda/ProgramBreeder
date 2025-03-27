using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Interpreter;
using System.Diagnostics;

namespace ProgramBreeder
{
	abstract class SearchAlgorithm
	{
		protected void printMSG(string message, bool quiet = false)
		{
			if (quiet)
				return;
			Console.WriteLine(message);
		}

		protected TrainingSamplesGenerator generator;
		protected Interpret i;
		protected bool quiet = false;
		//protected TimeSpan timeLimit = TimeSpan.FromMinutes(5);
		protected Stopwatch watch;

		public abstract SolutionProgram search(TimeSpan timeLimit);

		/// <summary>
		/// Returns the percentage of correctly answered tests
		/// </summary>
		/// <param name="batchSize"></param>
		/// <param name="p"></param>
		/// <returns></returns>
		protected virtual IEvaluation evaluate(int batchSize, SolutionProgram p)
		{
			int correctCount = 0;
			Dictionary<int, List<(int nodeVal, int expectedOutput)>> intVals = new Dictionary<int, List<(int nodeVal, int expectedOutput)>>();
			Dictionary<int, List<(bool nodeVal, int expectedOutput)>> boolVals = new Dictionary<int, List<(bool nodeVal, int expectedOutput)>>();

			//var samples = generator.generateSamples(batchSize).ToList();
			foreach (var sample in generator.generateStratifiedSamples(batchSize))
			{
				p.evaluate(sample, i);
				bool isCorrect = sample.isCorrectlyAnswered;
				printMSG(sample.ToString() + "\treal output: " + sample.realOutputs2String + " " + (isCorrect ? "OK" : "WRONG"), true);
				if (isCorrect)
					correctCount++;
				logData(i, intVals, boolVals, sample);
			}

			var correctness = (double)(correctCount) / batchSize;
			var correlation = getMaxCorelation(intVals, boolVals);
			//return ((double)(correctCount * 100) / batchSize);
			//return correlation

			var res = new Evaluation1(correctness, correlation);

			return res;
		}

		protected void logData(Interpret i, Dictionary<int, List<(int nodeVal, int expectedOutput)>> intVals, 
			Dictionary<int, List<(bool nodeVal, int expectedOutput)>> boolVals, TrainingSample sample)
		{
			foreach (var item in i.boolNodesValues)
			{
				if (!boolVals.ContainsKey(item.Key))
					boolVals.Add(item.Key, new List<(bool nodeVal, int expectedOutput)>());
				boolVals[item.Key].Add((item.Value, sample.desiredOutputs.First()));	// only logging the FIRST output !!!!
			}
			foreach (var item in i.intNodesValues)
			{
				if (!intVals.ContainsKey(item.Key))
					intVals.Add(item.Key, new List<(int nodeVal, int expectedOutput)>());
				intVals[item.Key].Add((item.Value, sample.desiredOutputs.First()));     // only logging the FIRST output !!!!
			}
		}

		protected double getMaxCorelation(Dictionary<int, List<(int nodeVal, int expectedOutput)>> intVals, Dictionary<int, 
			List<(bool nodeVal, int expectedOutput)>> boolVals)
		{
			if (intVals.Count == 0 || boolVals.Count == 0) return 0;
			var correlationsPerOutputPerVariable = new List<double>();
			foreach (var intVar in intVals.Values)
			{
				var correlation = getCorrelation(intVar);
				correlationsPerOutputPerVariable.Add(correlation);
			}
			foreach (var boolVar in boolVals.Values)
			{
				var correlation = getCorrelation(boolVar.Select(q => q.nodeVal ? (1, q.expectedOutput) : (0, q.expectedOutput)).ToList());
				correlationsPerOutputPerVariable.Add(correlation);
			}
			
			return correlationsPerOutputPerVariable.Max(q => q);
		}

		private double getCorrelation(List<(int nodeVal, int expectedOutput)> data)
		{
			var res = Utils.StatisticalUtils.ComputeCorrelation(data);
			if (Double.IsNaN(res)) return 0;
			return res > 0 ? res : -res;
		}

		protected SearchAlgorithm(TrainingSamplesGenerator generator)
		{
			this.watch = new Stopwatch();
			this.generator = generator;
			this.i = new Interpret();
		}

		/// <summary>
		/// Adds evaluations to each program in the sequence
		/// </summary>
		/// <param name="batchSize"></param>
		/// <param name="programs"></param>
		protected virtual void addEvaluation(int batchSize, List<EvaluatedEntity<SolutionProgram>> programs)
		{
			for (int i = 0; i < programs.Count; i++)
			{
				IEvaluation evaluation = evaluate(batchSize, programs[i].item);
				programs[i].value = evaluation;
			}
		}
	}

	/// <summary>
	/// Creates an initial randomProgram and then modifies it by series of random mutations. In each step, the best performing mutated program is selected and others are discarted. 
	/// This goes on until time runs out or until 100% performance is achieved.
	/// </summary>
	class RandomMutationSearch : SearchAlgorithm
	{
		private int mutationsInStep;
		private List<EvaluatedEntity<SolutionProgram>> mutatedPrograms;
		private int batchSize = 100;
		private NodeTypeFrequencyProfile profile;
		PointMutation mutator;
		private Selector<SolutionProgram> selector = new TournamentSelector<SolutionProgram>();
		private int treesDepth = 5;

		public RandomMutationSearch(TrainingSamplesGenerator generator, int mutationsInEachStep, NodeTypeFrequencyProfile profile)
			:base(generator)
		{
			this.mutationsInStep = mutationsInEachStep;
			this.profile = profile;
			this.mutator = new PointMutation(profile, 3);
			this.mutatedPrograms = new List<EvaluatedEntity<SolutionProgram>>();
		}

		public override SolutionProgram search(TimeSpan timeLimit)
		{
			watch.Start();

			SolutionProgram current = new SolutionProgram((DirectiveNode)NodeCreator.defaultCreator().
				createRandomTree(NodeClass.directive, profile, treesDepth, new ProgramStatistics(generator.properties)), generator.properties);
			
			int steps = 0;
			while (watch.Elapsed < timeLimit)
			{
				steps++;
				mutatedPrograms.Clear();
				for (int i = 0; i < mutationsInStep; i++)
				{
                    SolutionProgram mutated = (SolutionProgram)current.Clone();
					//new GraphVisualizer().visualizeDialog(ProgramTreeDrawer.createGraph(mutated));
					mutator.modify(mutated);
					mutatedPrograms.Add(new EvaluatedEntity<SolutionProgram>(mutated, null));
				}
				mutatedPrograms.Add(new EvaluatedEntity<SolutionProgram>(new SolutionProgram((DirectiveNode)NodeCreator
					.defaultCreator().createRandomTree(NodeClass.directive, profile, 3, new ProgramStatistics(generator.properties)), generator.properties), null));
				addEvaluation(batchSize, mutatedPrograms);
				var selected = selector.select(mutatedPrograms);
				current = selected.item;
				if (selected.value.percCorrect() >= 80)	//more than 99% accuracy reached -> ending the search.
				{
					printMSG("Best evaluation: " + selected.value);
					printMSG("Best program: " + selected.item.ToString());
					return selected.item;
				}

				printMSG("Steps: " + steps);
				printMSG("Selected evaluation: " + selected.value);
				printMSG("Best program: " + mutatedPrograms.Where(p => p.value.toDouble() >= mutatedPrograms.Max(q => q.value.toDouble())).First().item.ToString());
			}
			watch.Stop();
			return mutatedPrograms.Where(p => p.value.toDouble() >= mutatedPrograms.Max(q => q.value.toDouble())).First().item;
		}
	}

	/// <summary>
	/// Keeps creating random programs, evaluating them and storing the one with best performance
	/// </summary>
	class RandomSearch : SearchAlgorithm
	{
		NodeTypeFrequencyProfile profile;
		int maxDepth;
		int batchSize;

		public override SolutionProgram search(TimeSpan timeLimit)
		{
			watch = Stopwatch.StartNew();
			var bestProgram = new SolutionProgram((DirectiveNode)NodeCreator.defaultCreator()
				.createRandomTree(NodeClass.directive, profile, maxDepth, new ProgramStatistics(generator.properties)), generator.properties);
			var bestPerformance = evaluate(batchSize, bestProgram);
			Console.WriteLine("best program: ");
			Console.WriteLine(bestProgram.ToString());
			Console.WriteLine($"performance: {bestPerformance}");

			while (watch.Elapsed < timeLimit)
			{
				var program = new SolutionProgram((DirectiveNode)NodeCreator.defaultCreator()
					.createRandomTree(NodeClass.directive, profile, maxDepth, new ProgramStatistics(generator.properties)), generator.properties);
				var performance = evaluate(batchSize, program);
				if (performance.toDouble() > bestPerformance.toDouble())
				{
					bestPerformance = performance;
					bestProgram = program;
					Console.WriteLine("best program: ");
					Console.WriteLine(bestProgram.ToString());
					Console.WriteLine($"performance: {bestPerformance}");
				}
			}
			return bestProgram;
		}

		public RandomSearch(TrainingSamplesGenerator gen, int maxDepth, NodeTypeFrequencyProfile profile, int batchSize = 128)
			:base(gen)
		{
			this.profile = profile;
			this.maxDepth = maxDepth;
			this.batchSize = batchSize;
		}
	}

	class FullEnumerationSearch : SearchAlgorithm
	{
		int batchSize;

		public FullEnumerationSearch(TrainingSamplesGenerator generator, int batchSize = 128)
			: base(generator)
		{
			this.batchSize = batchSize;
		}

		public override SolutionProgram search(TimeSpan timeLimit)
		{
			watch = Stopwatch.StartNew();
			SolutionProgram bestProgram = null;
			double bestPerformance = -1d;

			int depth = 0;
			while(true)
			{
				depth++;
				Console.WriteLine($"Depth: {depth}");
				//Console.WriteLine(SearchMethodsSupport.enumerateAllTrees(NodeClass.directive, depth).Count());
				foreach (var item in SearchMethodsSupport.enumerateAllTrees(NodeClass.directive, depth))
				{
					if (watch.Elapsed > timeLimit)
						return bestProgram;

					var program = new SolutionProgram((DirectiveNode)item, generator.properties);
					var performance = evaluate(batchSize, program).toDouble();
					//Console.WriteLine(program.ToString());
					//Console.WriteLine($"performance: {performance}");

					if (performance > bestPerformance)
					{
						bestPerformance = performance;
						bestProgram = program;
						Console.WriteLine("best program: ");
						Console.Write(bestProgram.ToString());
						Console.WriteLine($"performance: {bestPerformance} %");
						Console.WriteLine();
						if (performance >= 100)
						{
							Console.WriteLine("solution found");
							return bestProgram;
						}
					}
				}
			}		
		}
	}
}
