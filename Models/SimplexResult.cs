using System.Collections.Generic;

namespace SimplexMethodWPF.Models
{
    public class SimplexResult
    {
        public bool HasSolution { get; set; }
        public bool IsUnbounded { get; set; }
        public double OptimalValue { get; set; }
        public Dictionary<string, double> OptimalSolution { get; set; }
        public List<SimplexTable> Tables { get; set; }
        public string ErrorMessage { get; set; }

        public SimplexResult()
        {
            OptimalSolution = new Dictionary<string, double>();
            Tables = new List<SimplexTable>();
        }
    }
}