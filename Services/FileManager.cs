using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SimplexMethodWPF.Services
{
    public class FileManager
    {
        public class FileData
        {
            public int VariablesCount { get; set; }
            public int ConstraintsCount { get; set; }
            public bool IsMaximization { get; set; }
            public double[] ObjectiveCoefficients { get; set; }
            public double[,] ConstraintCoefficients { get; set; }
            public double[] RightHandSide { get; set; }
            public string[] ConstraintTypes { get; set; } // Додано для типів обмежень
        }

        public FileData LoadFromFile(string filePath)
        {
            try
            {
                var lines = File.ReadAllLines(filePath);
                if (lines.Length < 2)
                    throw new Exception("Файл має містити принаймні 2 рядки");

                // Перший рядок: кількість змінних, обмежень, тип
                var firstLine = lines[0].Split(',');
                if (firstLine.Length != 3)
                    throw new Exception("Перший рядок має формат: змінні,обмеження,тип");

                var data = new FileData
                {
                    VariablesCount = int.Parse(firstLine[0]),
                    ConstraintsCount = int.Parse(firstLine[1]),
                    IsMaximization = firstLine[2].Trim().ToLower() == "max"
                };

                // Другий рядок: цільова функція
                data.ObjectiveCoefficients = ParseObjective(lines[1], data.VariablesCount);

                // Наступні рядки: обмеження
                data.ConstraintCoefficients = new double[data.ConstraintsCount, data.VariablesCount];
                data.RightHandSide = new double[data.ConstraintsCount];
                data.ConstraintTypes = new string[data.ConstraintsCount];

                for (int i = 0; i < data.ConstraintsCount; i++)
                {
                    if (i + 2 >= lines.Length)
                        throw new Exception($"Недостатньо рядків для обмежень. Очікувалось {data.ConstraintsCount}");

                    ParseConstraint(lines[i + 2], data.ConstraintCoefficients, data.RightHandSide,
                                  data.ConstraintTypes, i, data.VariablesCount);
                }

                return data;
            }
            catch (Exception ex)
            {
                throw new Exception($"Помилка читання файлу: {ex.Message}");
            }
        }

        private double[] ParseObjective(string line, int variablesCount)
        {
            var coefficients = new double[variablesCount];

            // Регулярний вираз для знаходження коефіцієнтів
            var pattern = @"([+-]?\s*\d*(?:\.\d+)?)\s*x_(\d+)";
            var matches = Regex.Matches(line, pattern);

            foreach (Match match in matches)
            {
                var coeffStr = match.Groups[1].Value.Replace(" ", "");
                var varIndex = int.Parse(match.Groups[2].Value) - 1;

                if (varIndex >= 0 && varIndex < variablesCount)
                {
                    if (string.IsNullOrEmpty(coeffStr) || coeffStr == "+")
                        coefficients[varIndex] = 1;
                    else if (coeffStr == "-")
                        coefficients[varIndex] = -1;
                    else
                        coefficients[varIndex] = double.Parse(coeffStr, CultureInfo.InvariantCulture);
                }
            }

            return coefficients;
        }

        public void SaveExampleFile(string filePath)
        {
            try
            {
                var exampleLines = new string[]
                {
            "2,4,max",
            "-3x_1+x_2",
            "x_1+2x_2≥10",
            "3x_1+x_2≥15",
            "x_1+x_2≤12",
            "x_1≤8"
                };

                File.WriteAllLines(filePath, exampleLines);
            }
            catch (Exception ex)
            {
                throw new Exception($"Помилка збереження прикладу: {ex.Message}");
            }
        }

        private void ParseConstraint(string line, double[,] coefficients, double[] rhs,
                                   string[] types, int constraintIndex, int variablesCount)
        {
            // ВИПРАВЛЕННЯ: Підтримка ≤, ≥, =
            string[] operators = { "≤", "<=", "≥", ">=", "=" };
            string actualOperator = "";
            string[] parts = null;

            foreach (var op in operators)
            {
                if (line.Contains(op))
                {
                    actualOperator = op;
                    parts = line.Split(new string[] { op }, StringSplitOptions.None);
                    break;
                }
            }

            if (parts == null || parts.Length != 2)
                throw new Exception($"Некоректне обмеження: {line}");

            // Зберігаємо тип обмеження
            if (actualOperator == "≤" || actualOperator == "<=")
                types[constraintIndex] = "≤";
            else if (actualOperator == "≥" || actualOperator == ">=")
                types[constraintIndex] = "≥";
            else
                types[constraintIndex] = "=";

            // Ліва частина
            var leftSide = parts[0].Trim();
            var pattern = @"([+-]?\s*\d*(?:\.\d+)?)\s*x_(\d+)";
            var matches = Regex.Matches(leftSide, pattern);

            foreach (Match match in matches)
            {
                var coeffStr = match.Groups[1].Value.Replace(" ", "");
                var varIndex = int.Parse(match.Groups[2].Value) - 1;

                if (varIndex >= 0 && varIndex < variablesCount)
                {
                    double coeff;
                    if (string.IsNullOrEmpty(coeffStr) || coeffStr == "+")
                        coeff = 1;
                    else if (coeffStr == "-")
                        coeff = -1;
                    else
                        coeff = double.Parse(coeffStr, CultureInfo.InvariantCulture);

                    coefficients[constraintIndex, varIndex] = coeff;
                }
            }

            // Права частина
            rhs[constraintIndex] = double.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
        }

        public void SaveToFile(string filePath, FileData data)
        {
            try
            {
                var lines = new List<string>();

                // Перший рядок
                lines.Add($"{data.VariablesCount},{data.ConstraintsCount},{(data.IsMaximization ? "max" : "min")}");

                // Цільова функція
                var objectiveStr = "";
                for (int i = 0; i < data.VariablesCount; i++)
                {
                    var coeff = data.ObjectiveCoefficients[i];
                    if (Math.Abs(coeff) > 1e-10)
                    {
                        if (objectiveStr.Length > 0 && coeff > 0)
                            objectiveStr += "+";
                        objectiveStr += $"{coeff:F3}x_{i + 1}";
                    }
                }
                lines.Add(objectiveStr);

                // Обмеження
                for (int i = 0; i < data.ConstraintsCount; i++)
                {
                    var constraintStr = "";
                    for (int j = 0; j < data.VariablesCount; j++)
                    {
                        var coeff = data.ConstraintCoefficients[i, j];
                        if (Math.Abs(coeff) > 1e-10)
                        {
                            if (constraintStr.Length > 0 && coeff > 0)
                                constraintStr += "+";
                            constraintStr += $"{coeff:F3}x_{j + 1}";
                        }
                    }

                    string op = data.ConstraintTypes?[i] ?? "≤";
                    constraintStr += $"{op}{data.RightHandSide[i]:F3}";
                    lines.Add(constraintStr);
                }

                File.WriteAllLines(filePath, lines);
            }
            catch (Exception ex)
            {
                throw new Exception($"Помилка збереження файлу: {ex.Message}");
            }
        }
    }
}