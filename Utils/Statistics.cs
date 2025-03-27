using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.Statistics;


namespace Utils
{

	public static class StatisticalUtils
	{
		/// <summary>
		/// Computes correlation between set of pairs of values of two variables.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static double ComputeCorrelation(List<(int nodeVal, int expectedOutput)> data)
		{
			return Correlation.Pearson(data.Select(x => (double)x.Item1), data.Select(x => (double)x.Item2));
		}

		/// <summary>
		/// Computes correlation between set of pairs of values of two variables.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static double ComputeCorrelation(IList<double> data1, IList<double> data2)
		{
			return Correlation.Pearson(data1, data2);
		}
	}

}
