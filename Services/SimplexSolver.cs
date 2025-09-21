using System;
using System.Collections.Generic;
using System.Linq;
using SimplexMethodWPF.Models;

namespace SimplexMethodWPF.Services
{
    public class SimplexSolver
    {
        public SimplexResult Solve(double[] objective, double[,] constraints, double[] rhs,
                          string[] constraintTypes, bool isMaximization = true)
        {
            var result = new SimplexResult();

            try
            {
                if (!ValidateInput(objective, constraints, rhs, constraintTypes))
                {
                    result.ErrorMessage = "Некоректні вхідні дані";
                    return result;
                }

                // Обробка різних типів обмежень
                var (newObjective, newConstraints, newRhs, variables, originalVarsCount) =
                    ConvertToCanonicalForm(objective, constraints, rhs, constraintTypes, isMaximization);

                var table = CreateInitialTable(newObjective, newConstraints, newRhs, variables, originalVarsCount);
                if (table == null)
                {
                    result.ErrorMessage = "Помилка при створенні початкової таблиці";
                    return result;
                }

                result.Tables.Add(table);

                // Основний ітераційний цикл симплекс-методу
                int iteration = 1;
                const int maxIterations = 100;

                while (iteration <= maxIterations)
                {
                    // Перевірка критерію оптимальності
                    if (IsOptimal(table))
                    {
                        result.HasSolution = true;
                        result.OptimalValue = GetOptimalValue(table, isMaximization);
                        result.OptimalSolution = GetSolution(table, originalVarsCount);
                        break;
                    }

                    // Знаходження опорного стовпця
                    int pivotCol = FindPivotColumn(table);
                    if (pivotCol == -1)
                    {
                        result.ErrorMessage = "Не вдалося знайти опорний стовпець";
                        break;
                    }

                    // Перевірка на необмеженість
                    if (IsUnbounded(table, pivotCol))
                    {
                        result.IsUnbounded = true;
                        result.ErrorMessage = "Задача не має обмеженого розв'язку";
                        break;
                    }

                    // Знаходження опорного рядка
                    int pivotRow = FindPivotRow(table, pivotCol);
                    if (pivotRow == -1)
                    {
                        result.ErrorMessage = "Не вдалося знайти опорний рядок";
                        break;
                    }

                    // Встановлення опорних елементів
                    table.PivotRow = pivotRow;
                    table.PivotColumn = pivotCol;

                    // Виконання симплекс-перетворення
                    table = Pivot(table, pivotRow, pivotCol);
                    if (table == null)
                    {
                        result.ErrorMessage = "Помилка при виконанні симплекс-перетворення";
                        break;
                    }

                    table.StepNumber = iteration;
                    table.Description = $"Ітерація {iteration} (опорний елемент: рядок {pivotRow + 1}, стовпець {pivotCol + 1})";

                    result.Tables.Add(table);
                    iteration++;
                }

                if (iteration > maxIterations)
                {
                    result.ErrorMessage = "Перевищено максимальну кількість ітерацій";
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Помилка: {ex.Message}";
            }

            return result;
        }

        // ДО КАНОНІЧНОЇ
        private (double[], double[,], double[], string[], int) ConvertToCanonicalForm(
    double[] objective, double[,] constraints, double[] rhs, string[] constraintTypes, bool isMaximization)
        {
            int originalVarsCount = objective.Length;
            int numConstraints = constraints.GetLength(0);

            // Підраховуємо кількість додаткових змінних
            int slackVars = 0;     // для ≤
            int surplusVars = 0;   // для ≥ (надлишкові)
            int artificialVars = 0; // для ≥ та = (штучні для методу великого M)

            for (int i = 0; i < numConstraints; i++)
            {
                if (constraintTypes[i] == "≤")
                    slackVars++;
                else if (constraintTypes[i] == "≥")
                {
                    surplusVars++;
                    artificialVars++; // Додаємо штучну змінну для ≥
                }
                else if (constraintTypes[i] == "=")
                    artificialVars++;
            }

            int totalVars = originalVarsCount + slackVars + surplusVars + artificialVars;

            // Розширена цільова функція з великим M
            var newObjective = new double[totalVars];
            const double BigM = 1000000; // Велике M

            for (int i = 0; i < originalVarsCount; i++)
            {
                newObjective[i] = isMaximization ? objective[i] : -objective[i];
            }

            // Розширені обмеження
            var newConstraints = new double[numConstraints, totalVars];
            var newRhs = new double[numConstraints];

            int slackIndex = originalVarsCount;
            int surplusIndex = originalVarsCount + slackVars;
            int artificialIndex = originalVarsCount + slackVars + surplusVars;

            for (int i = 0; i < numConstraints; i++)
            {
                // Копіюємо оригінальні коефіцієнти
                for (int j = 0; j < originalVarsCount; j++)
                {
                    newConstraints[i, j] = constraints[i, j];
                }

                if (constraintTypes[i] == "≤")
                {
                    // ax + s = b (слабка змінна)
                    newConstraints[i, slackIndex] = 1.0;
                    slackIndex++;
                    newRhs[i] = rhs[i];
                }
                else if (constraintTypes[i] == "≥")
                {
                    // ax - u + v = b (надлишкова u, штучна v)
                    newConstraints[i, surplusIndex] = -1.0; // Надлишкова змінна
                    newConstraints[i, artificialIndex] = 1.0; // Штучна змінна

                    // Штучна змінна в цільовій функції з коефіцієнтом -M
                    newObjective[artificialIndex] = isMaximization ? -BigM : BigM;

                    surplusIndex++;
                    artificialIndex++;
                    newRhs[i] = rhs[i];
                }
                else // "="
                {
                    // ax + v = b (тільки штучна змінна)
                    newConstraints[i, artificialIndex] = 1.0;
                    newObjective[artificialIndex] = isMaximization ? -BigM : BigM;
                    artificialIndex++;
                    newRhs[i] = rhs[i];
                }
            }

            // Назви змінних
            var variables = new string[totalVars];
            int index = 0;

            // Оригінальні змінні
            for (int i = 0; i < originalVarsCount; i++)
            {
                variables[index++] = $"x{i + 1}";
            }

            // Слабкі змінні
            for (int i = 0; i < slackVars; i++)
            {
                variables[index++] = $"s{i + 1}";
            }

            // Надлишкові змінні
            for (int i = 0; i < surplusVars; i++)
            {
                variables[index++] = $"u{i + 1}";
            }

            // Штучні змінні
            for (int i = 0; i < artificialVars; i++)
            {
                variables[index++] = $"v{i + 1}";
            }

            return (newObjective, newConstraints, newRhs, variables, originalVarsCount);
        }

        // Перевірка валідації
        private bool ValidateInput(double[] objective, double[,] constraints, double[] rhs, string[] constraintTypes)
        {
            if (objective == null || constraints == null || rhs == null || constraintTypes == null)
                return false;

            if (objective.Length == 0 || rhs.Length == 0)
                return false;

            if (constraints.GetLength(0) != rhs.Length)
                return false;

            if (constraints.GetLength(1) != objective.Length)
                return false;

            if (constraintTypes.Length != rhs.Length)
                return false;

            // ВИПРАВЛЕНО: Дозволяємо від'ємні RHS для ≥ обмежень
            for (int i = 0; i < rhs.Length; i++)
            {
                if (constraintTypes[i] == "≤" && rhs[i] < 0)
                    return false;
                // Для ≥ та = дозволяємо будь-які RHS
            }

            return true;
        }

        // ПЕРША СТ
        private SimplexTable CreateInitialTable(double[] objective, double[,] constraints,
    double[] rhs, string[] variables, int originalVarsCount)
        {
            try
            {
                int numConstraints = constraints.GetLength(0);
                int totalVariables = constraints.GetLength(1);

                int rows = numConstraints + 1;
                int cols = totalVariables + 1;

                var table = new SimplexTable(rows, cols);
                table.Variables = new string[variables.Length];
                Array.Copy(variables, table.Variables, variables.Length);
                table.Description = "Початкова симплекс-таблиця (метод великого M)";
                table.OriginalVarsCount = originalVarsCount;

                // Заповнення обмежень
                for (int i = 0; i < numConstraints; i++)
                {
                    for (int j = 0; j < totalVariables; j++)
                    {
                        table.Table[i, j] = constraints[i, j];
                    }
                    table.Table[i, cols - 1] = rhs[i];

                    // ВИПРАВЛЕНО: Знаходження базисної змінної
                    // Шукаємо стовпець з коефіцієнтом 1 і всіма іншими нулями
                    for (int j = originalVarsCount; j < totalVariables; j++)
                    {
                        if (Math.Abs(constraints[i, j] - 1.0) < 1e-10)
                        {
                            // Перевіряємо, чи це справді базисна змінна
                            bool isBasic = true;
                            for (int k = 0; k < numConstraints; k++)
                            {
                                if (k != i && Math.Abs(constraints[k, j]) > 1e-10)
                                {
                                    isBasic = false;
                                    break;
                                }
                            }

                            if (isBasic && i < table.BasicVariables.Length && j < variables.Length)
                            {
                                table.BasicVariables[i] = variables[j];
                                break;
                            }
                        }
                    }
                }

                // ВИПРАВЛЕНО: Цільова функція з урахуванням методу великого M
                int lastRow = rows - 1;

                // Спочатку заповнюємо початкову цільову функцію
                for (int j = 0; j < Math.Min(objective.Length, totalVariables); j++)
                {
                    table.Table[lastRow, j] = -objective[j];
                }

                // ВИПРАВЛЕНО: Елімінуємо штучні змінні з цільової функції
                for (int i = 0; i < numConstraints; i++)
                {
                    string basicVar = table.BasicVariables[i];
                    if (basicVar != null && basicVar.StartsWith("v")) // Штучна змінна
                    {
                        // Знаходимо індекс штучної змінної
                        int artificialIndex = -1;
                        for (int j = 0; j < variables.Length; j++)
                        {
                            if (variables[j] == basicVar)
                            {
                                artificialIndex = j;
                                break;
                            }
                        }

                        if (artificialIndex >= 0)
                        {
                            // Елімінуємо штучну змінну: Z-ряд = Z-ряд - M * обмеження[i]
                            double M = Math.Abs(objective[artificialIndex]);
                            for (int j = 0; j < totalVariables; j++)
                            {
                                table.Table[lastRow, j] -= M * constraints[i, j];
                            }
                            table.Table[lastRow, cols - 1] -= M * rhs[i];
                        }
                    }
                }

                return table;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ОПТ ЧЕК
        private bool IsOptimal(SimplexTable table)
        {
            if (table?.Table == null)
                return false;

            int lastRow = table.Table.GetLength(0) - 1;
            int lastCol = table.Table.GetLength(1) - 1;

            if (lastRow < 0 || lastCol < 0)
                return false;

            for (int j = 0; j < lastCol; j++)
            {
                if (table.Table[lastRow, j] < -1e-10)
                    return false;
            }
            return true;
        }

        //
        private int FindPivotColumn(SimplexTable table)
        {
            if (table?.Table == null)
                return -1;

            int lastRow = table.Table.GetLength(0) - 1;
            int lastCol = table.Table.GetLength(1) - 1;

            if (lastRow < 0 || lastCol <= 0)
                return -1;

            // При однакових коефіцієнтах обираємо стовпець з найбільшим індексом
            double minValue = 0;
            int pivotCol = -1;

            for (int j = 0; j < lastCol; j++)
            {
                if (table.Table[lastRow, j] < minValue)
                {
                    minValue = table.Table[lastRow, j];
                    pivotCol = j;
                }
                else if (Math.Abs(table.Table[lastRow, j] - minValue) < 1e-10 && minValue < 0)
                {
                    // При однаковому значенні обираємо стовпець з більшим індексом
                    if (j > pivotCol)
                    {
                        pivotCol = j;
                    }
                }
            }

            return pivotCol;
        }
    
        //чи умови необм задача
        private bool IsUnbounded(SimplexTable table, int pivotCol)
        {
            if (table?.Table == null || pivotCol < 0)
                return true;

            int lastRow = table.Table.GetLength(0) - 1;

            if (lastRow <= 0 || pivotCol >= table.Table.GetLength(1))
                return true;

            for (int i = 0; i < lastRow; i++)
            {
                if (table.Table[i, pivotCol] > 1e-10)
                    return false;
            }
            return true;
        }

        private int FindPivotRow(SimplexTable table, int pivotCol)
        {
            if (table?.Table == null || pivotCol < 0)
                return -1;

            int lastRow = table.Table.GetLength(0) - 1;
            int lastCol = table.Table.GetLength(1) - 1;

            if (lastRow <= 0 || lastCol <= 0 || pivotCol >= lastCol)
                return -1;

            int pivotRow = -1;
            double minRatio = double.MaxValue;

            for (int i = 0; i < lastRow; i++)
            {
                if (table.Table[i, pivotCol] > 1e-10)
                {
                    double ratio = table.Table[i, lastCol] / table.Table[i, pivotCol];
                    if (ratio >= 0 && ratio < minRatio)
                    {
                        minRatio = ratio;
                        pivotRow = i;
                    }
                }
            }

            return pivotRow;
        }

        private SimplexTable Pivot(SimplexTable table, int pivotRow, int pivotCol)
        {
            if (table?.Table == null || pivotRow < 0 || pivotCol < 0)
                return null;

            try
            {
                var newTable = table.Copy();
                int rows = table.Table.GetLength(0);
                int cols = table.Table.GetLength(1);

                if (pivotRow >= rows || pivotCol >= cols)
                    return null;

                double pivot = table.Table[pivotRow, pivotCol];

                if (Math.Abs(pivot) < 1e-10)
                    return null;

                // Нормалізація опорного рядка (все поділити
                for (int j = 0; j < cols; j++)
                {
                    newTable.Table[pivotRow, j] = table.Table[pivotRow, j] / pivot;
                }

                // ОБНУЛЕННЯ І ПРАВИЛО ТРИКУТНИКА
                for (int i = 0; i < rows; i++)
                {
                    if (i != pivotRow)
                    {
                        double multiplier = table.Table[i, pivotCol];
                        for (int j = 0; j < cols; j++)
                        {
                            newTable.Table[i, j] = table.Table[i, j] - multiplier * newTable.Table[pivotRow, j];
                        }
                    }
                }

                // Оновлення базисної змінної
                if (pivotRow < newTable.BasicVariables.Length &&
                    pivotCol < table.Variables.Length)
                {
                    newTable.BasicVariables[pivotRow] = table.Variables[pivotCol];
                }

                return newTable;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private double GetOptimalValue(SimplexTable table, bool isMaximization)
        {
            if (table?.Table == null)
                return 0;

            int lastRow = table.Table.GetLength(0) - 1;
            int lastCol = table.Table.GetLength(1) - 1;

            if (lastRow < 0 || lastCol < 0)
                return 0;

            double value = table.Table[lastRow, lastCol];
            return isMaximization ? value : -value;
        }


        //Отримання розв'язку
        private Dictionary<string, double> GetSolution(SimplexTable table, int originalVarsCount)
        {
            var solution = new Dictionary<string, double>();

            if (table?.Variables == null || table.BasicVariables == null)
                return solution;

            int lastCol = table.Table.GetLength(1) - 1;

            // Ініціалізація тільки оригінальних змінних
            for (int i = 0; i < originalVarsCount; i++)
            {
                solution[$"x{i + 1}"] = 0;
            }

            // Встановлення значень базисних змінних
            for (int i = 0; i < Math.Min(table.BasicVariables.Length, table.Table.GetLength(0) - 1); i++)
            {
                string basicVar = table.BasicVariables[i];
                if (basicVar != null && basicVar.StartsWith("x") && lastCol >= 0)
                {
                    // Тільки для оригінальних змінних
                    if (int.TryParse(basicVar.Substring(1), out int varNum) && varNum <= originalVarsCount)
                    {
                        solution[basicVar] = Math.Max(0, table.Table[i, lastCol]);
                    }
                }
            }

            return solution;
        }
    }
}