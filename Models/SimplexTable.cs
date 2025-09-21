using System;

namespace SimplexMethodWPF.Models
{
    public class SimplexTable
    {
        public double[,] Table { get; set; }
        public string[] BasicVariables { get; set; }
        public string[] Variables { get; set; }
        public int StepNumber { get; set; }
        public string Description { get; set; }
        public int PivotRow { get; set; } = -1;
        public int PivotColumn { get; set; } = -1;
        public int OriginalVarsCount { get; set; } = 0; // Додане поле

        public SimplexTable(int rows, int cols)
        {
            if (rows <= 0 || cols <= 0)
            {
                throw new ArgumentException("Розміри таблиці повинні бути позитивними");
            }

            Table = new double[rows, cols];
            BasicVariables = new string[Math.Max(0, rows - 1)];
            StepNumber = 0;
            Description = "";
        }

        public SimplexTable Copy()
        {
            try
            {
                var copy = new SimplexTable(Table.GetLength(0), Table.GetLength(1));

                for (int i = 0; i < Table.GetLength(0); i++)
                {
                    for (int j = 0; j < Table.GetLength(1); j++)
                    {
                        copy.Table[i, j] = Table[i, j];
                    }
                }

                if (BasicVariables != null)
                {
                    copy.BasicVariables = new string[BasicVariables.Length];
                    for (int i = 0; i < BasicVariables.Length; i++)
                    {
                        copy.BasicVariables[i] = BasicVariables[i];
                    }
                }

                if (Variables != null)
                {
                    copy.Variables = new string[Variables.Length];
                    for (int i = 0; i < Variables.Length; i++)
                    {
                        copy.Variables[i] = Variables[i];
                    }
                }

                copy.StepNumber = StepNumber;
                copy.Description = Description;
                copy.PivotRow = PivotRow;
                copy.PivotColumn = PivotColumn;
                copy.OriginalVarsCount = OriginalVarsCount; // Копіюємо нове поле

                return copy;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}