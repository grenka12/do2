using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SimplexMethodWPF.Models;

namespace SimplexMethodWPF.Services
{
    public class UIManager
    {
        private StackPanel pnlObjective;
        private StackPanel pnlConstraints;
        private StackPanel pnlResults;
        private Grid gridTable;
        private ComboBox cmbTables;
        private CheckBox chkMaximization;

        private List<TextBox> objectiveTextBoxes;
        private List<List<TextBox>> constraintTextBoxes;
        private List<TextBox> rhsTextBoxes;
        private List<ComboBox> constraintTypeComboBoxes; // ДОДАНО для типів обмежень

        public UIManager(StackPanel objective, StackPanel constraints, StackPanel results,
                        Grid table, ComboBox tables, CheckBox maximization)
        {
            pnlObjective = objective;
            pnlConstraints = constraints;
            pnlResults = results;
            gridTable = table;
            cmbTables = tables;
            chkMaximization = maximization;

            objectiveTextBoxes = new List<TextBox>();
            constraintTextBoxes = new List<List<TextBox>>();
            rhsTextBoxes = new List<TextBox>();
            constraintTypeComboBoxes = new List<ComboBox>(); // ДОДАНО
        }

        public void CreateObjectivePanel(int variablesCount)
        {
            pnlObjective.Children.Clear();
            objectiveTextBoxes.Clear();

            for (int i = 0; i < variablesCount; i++)
            {
                var textBox = new TextBox
                {
                    Width = 60,
                    Height = 25,
                    Text = "0",
                    Margin = new Thickness(2)
                };
                objectiveTextBoxes.Add(textBox);
                pnlObjective.Children.Add(textBox);

                var label = new Label
                {
                    Content = $"x{i + 1}",
                    Margin = new Thickness(2)
                };
                pnlObjective.Children.Add(label);

                if (i < variablesCount - 1)
                {
                    var plusLabel = new Label
                    {
                        Content = "+",
                        Margin = new Thickness(2)
                    };
                    pnlObjective.Children.Add(plusLabel);
                }
            }

            var arrowLabel = new Label
            {
                Content = chkMaximization.IsChecked == true ? "→ max" : "→ min",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(10, 2, 2, 2)
            };
            pnlObjective.Children.Add(arrowLabel);
        }

        public void CreateConstraintsPanel(int variablesCount, int constraintsCount)
        {
            pnlConstraints.Children.Clear();
            constraintTextBoxes.Clear();
            rhsTextBoxes.Clear();
            constraintTypeComboBoxes.Clear(); // ДОДАНО

            for (int i = 0; i < constraintsCount; i++)
            {
                var rowPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 5, 0, 5)
                };

                var rowTextBoxes = new List<TextBox>();

                // Коефіцієнти змінних
                for (int j = 0; j < variablesCount; j++)
                {
                    var textBox = new TextBox
                    {
                        Width = 60,
                        Height = 25,
                        Text = "0",
                        Margin = new Thickness(2)
                    };
                    rowTextBoxes.Add(textBox);
                    rowPanel.Children.Add(textBox);

                    var label = new Label
                    {
                        Content = $"x{j + 1}",
                        Margin = new Thickness(2)
                    };
                    rowPanel.Children.Add(label);

                    if (j < variablesCount - 1)
                    {
                        var plusLabel = new Label
                        {
                            Content = "+",
                            Margin = new Thickness(2)
                        };
                        rowPanel.Children.Add(plusLabel);
                    }
                }

                constraintTextBoxes.Add(rowTextBoxes);

                // ВИПРАВЛЕННЯ: ComboBox для типу обмеження замість фіксованого ≤
                var constraintTypeCombo = new ComboBox
                {
                    Width = 50,
                    Height = 25,
                    Margin = new Thickness(10, 2, 10, 2),
                    FontSize = 14, // ЗБІЛЬШЕНО розмір шрифту для кращого відображення символів
                    FontFamily = new FontFamily("Segoe UI Symbol") // ДОДАНО шрифт для символів
                };

                // Додаємо варіанти з Unicode символами
                constraintTypeCombo.Items.Add("≤");
                constraintTypeCombo.Items.Add("≥");
                constraintTypeCombo.Items.Add("=");
                constraintTypeCombo.SelectedIndex = 0; // За замовчуванням ≤

                constraintTypeComboBoxes.Add(constraintTypeCombo);
                rowPanel.Children.Add(constraintTypeCombo);

                // Права частина
                var rhsTextBox = new TextBox
                {
                    Width = 60,
                    Height = 25,
                    Text = "0",
                    Margin = new Thickness(2)
                };
                rhsTextBoxes.Add(rhsTextBox);
                rowPanel.Children.Add(rhsTextBox);

                pnlConstraints.Children.Add(rowPanel);
            }
        }

        public void LoadDataToUI(FileManager.FileData data)
        {
            try
            {
                // Заповнення цільової функції
                for (int i = 0; i < Math.Min(data.ObjectiveCoefficients.Length, objectiveTextBoxes.Count); i++)
                {
                    objectiveTextBoxes[i].Text = data.ObjectiveCoefficients[i].ToString("F3", CultureInfo.InvariantCulture);
                }

                // Заповнення обмежень
                for (int i = 0; i < Math.Min(data.ConstraintsCount, constraintTextBoxes.Count); i++)
                {
                    for (int j = 0; j < Math.Min(data.VariablesCount, constraintTextBoxes[i].Count); j++)
                    {
                        constraintTextBoxes[i][j].Text = data.ConstraintCoefficients[i, j].ToString("F3", CultureInfo.InvariantCulture);
                    }
                    if (i < rhsTextBoxes.Count)
                    {
                        rhsTextBoxes[i].Text = data.RightHandSide[i].ToString("F3", CultureInfo.InvariantCulture);
                    }

                    // ДОДАНО: Завантаження типів обмежень
                    if (i < constraintTypeComboBoxes.Count && data.ConstraintTypes != null && i < data.ConstraintTypes.Length)
                    {
                        string constraintType = data.ConstraintTypes[i];
                        int index = constraintTypeComboBoxes[i].Items.IndexOf(constraintType);
                        if (index >= 0)
                        {
                            constraintTypeComboBoxes[i].SelectedIndex = index;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при завантаженні даних в інтерфейс: {ex.Message}", "Помилка");
            }
        }

        // ДОДАНО: Метод для отримання типів обмежень
        public string[] GetConstraintTypes()
        {
            var types = new string[constraintTypeComboBoxes.Count];
            for (int i = 0; i < constraintTypeComboBoxes.Count; i++)
            {
                types[i] = constraintTypeComboBoxes[i].SelectedItem?.ToString() ?? "≤";
            }
            return types;
        }

        public (double[], double[,], double[]) GetInputData()
        {
            try
            {
                var objective = objectiveTextBoxes.Select(tb =>
                    double.Parse(tb.Text.Replace(',', '.'), CultureInfo.InvariantCulture)).ToArray();

                var constraints = new double[constraintTextBoxes.Count,
                    constraintTextBoxes.Count > 0 ? constraintTextBoxes[0].Count : 0];

                for (int i = 0; i < constraintTextBoxes.Count; i++)
                {
                    for (int j = 0; j < constraintTextBoxes[i].Count; j++)
                    {
                        constraints[i, j] = double.Parse(constraintTextBoxes[i][j].Text.Replace(',', '.'),
                            CultureInfo.InvariantCulture);
                    }
                }

                var rhs = rhsTextBoxes.Select(tb =>
                    double.Parse(tb.Text.Replace(',', '.'), CultureInfo.InvariantCulture)).ToArray();

                return (objective, constraints, rhs);
            }
            catch (Exception)
            {
                return (null, null, null);
            }
        }

        // Решта методів залишаються без змін...
        public void DisplayResults(SimplexResult result)
        {
            pnlResults.Children.Clear();

            if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                var errorLabel = new TextBlock
                {
                    Text = result.ErrorMessage,
                    Foreground = Brushes.Red,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Margin = new Thickness(0, 10, 0, 10)
                };
                pnlResults.Children.Add(errorLabel);
            }

            if (result.HasSolution)
            {
                var valueLabel = new TextBlock
                {
                    Text = $"Оптимальне значення: {result.OptimalValue:F3}",
                    FontWeight = FontWeights.Bold,
                    FontSize = 16,
                    Margin = new Thickness(0, 10, 0, 10)
                };
                pnlResults.Children.Add(valueLabel);

                var solutionLabel = new TextBlock
                {
                    Text = "Оптимальний розв'язок:",
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Margin = new Thickness(0, 10, 0, 5)
                };
                pnlResults.Children.Add(solutionLabel);

                int originalCount = 0;
                if (result.Tables.Count > 0 && result.Tables[0].OriginalVarsCount > 0)
                {
                    originalCount = result.Tables[0].OriginalVarsCount;
                }
                else
                {
                    originalCount = result.OptimalSolution.Keys.Count(k =>
                        k.StartsWith("x") && int.TryParse(k.Substring(1), out int num) && num <= 10);
                }

                foreach (var kvp in result.OptimalSolution.Where(x =>
                    x.Key.StartsWith("x") &&
                    int.TryParse(x.Key.Substring(1), out int varNum) &&
                    varNum <= originalCount))
                {
                    var variableLabel = new TextBlock
                    {
                        Text = $"{kvp.Key} = {kvp.Value:F3}",
                        FontSize = 12,
                        Margin = new Thickness(20, 2, 0, 2)
                    };
                    pnlResults.Children.Add(variableLabel);
                }
            }

            if (result.IsUnbounded)
            {
                var unboundedLabel = new TextBlock
                {
                    Text = "Задача не має обмеженого розв'язку",
                    Foreground = Brushes.Orange,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Margin = new Thickness(0, 10, 0, 10)
                };
                pnlResults.Children.Add(unboundedLabel);
            }

            cmbTables.Items.Clear();
            for (int i = 0; i < result.Tables.Count; i++)
            {
                cmbTables.Items.Add($"Крок {i}: {result.Tables[i].Description}");
            }
            if (cmbTables.Items.Count > 0)
                cmbTables.SelectedIndex = 0;
        }

        public void DisplayTable(SimplexTable table)
        {
            if (table?.Table == null)
                return;

            try
            {
                gridTable.Children.Clear();
                gridTable.RowDefinitions.Clear();
                gridTable.ColumnDefinitions.Clear();

                int rows = table.Table.GetLength(0);
                int cols = table.Table.GetLength(1);

                if (rows == 0 || cols == 0)
                    return;

                int totalVariables = cols - 1;

                // Створення сітки з більшими розмірами
                for (int i = 0; i <= rows + 1; i++)
                {
                    gridTable.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }
                for (int j = 0; j <= totalVariables + 3; j++)
                {
                    gridTable.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                }

                // Перший рядок заголовків
                CreateTableCell("xb", 0, 0, true);
                CreateTableCell("cb", 0, 1, true);
                CreateTableCell("P0", 0, 2, true);

                for (int j = 0; j < totalVariables; j++)
                {
                    string varName;
                    double objCoeff;

                    if (table.Variables != null && j < table.Variables.Length)
                    {
                        varName = table.Variables[j];
                        objCoeff = GetObjectiveCoefficient(table, j);
                    }
                    else
                    {
                        varName = $"x{j + 1}";
                        objCoeff = (j < table.OriginalVarsCount) ? GetObjectiveCoefficient(table, j) : 0;
                    }

                    string header = $"{varName}={objCoeff:F0}";
                    CreateTableCell(header, 0, j + 3, true);
                }
                CreateTableCell("Співвідношення", 0, totalVariables + 3, true);

                // Другий рядок заголовків
                CreateTableCell("", 1, 0, true);
                CreateTableCell("", 1, 1, true);
                CreateTableCell("", 1, 2, true);

                for (int j = 0; j < totalVariables; j++)
                {
                    CreateTableCell($"P{j + 1}", 1, j + 3, true);
                }
                CreateTableCell("", 1, totalVariables + 3, true);

                // Заповнення рядків таблиці
                for (int i = 0; i < rows; i++)
                {
                    int currentRow = i + 2;

                    if (i < rows - 1)
                    {
                        string basicVar = (i < table.BasicVariables?.Length && table.BasicVariables[i] != null) ?
                            table.BasicVariables[i] : $"x{table.OriginalVarsCount + i + 1}";
                        CreateTableCell(basicVar, currentRow, 0, true);

                        double basicVarCoeff = GetBasicVariableCoefficient(table, basicVar);
                        CreateTableCell(basicVarCoeff.ToString("F0"), currentRow, 1, false);

                        CreateTableCell(table.Table[i, cols - 1].ToString("F3"), currentRow, 2, false);

                        for (int j = 0; j < totalVariables; j++)
                        {
                            bool isPivot = (i == table.PivotRow && j == table.PivotColumn);
                            bool isTriangleElement = (j == table.PivotColumn && table.PivotColumn >= 0);

                            CreateTableCellWithTriangle(table.Table[i, j].ToString("F3"), currentRow, j + 3,
                                false, isPivot, isTriangleElement);
                        }

                        string ratioText = GetRatioText(table, i);
                        CreateTableCell(ratioText, currentRow, totalVariables + 3, false);
                    }
                    else
                    {
                        CreateTableCell("Q", currentRow, 0, true);
                        CreateTableCell("=", currentRow, 1, true);
                        CreateTableCell(table.Table[i, cols - 1].ToString("F3"), currentRow, 2, false);

                        for (int j = 0; j < totalVariables; j++)
                        {
                            bool isTriangleElement = (j == table.PivotColumn && table.PivotColumn >= 0);
                            CreateTableCellWithTriangle(table.Table[i, j].ToString("F3"), currentRow, j + 3,
                                false, false, isTriangleElement);
                        }
                        CreateTableCell("", currentRow, totalVariables + 3, false);
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Помилка відображення: {ex.Message}");
            }
        }

        private void CreateTableCellWithTriangle(string content, int row, int col, bool isHeader,
            bool isPivot, bool isTriangleElement)
        {
            var textBlock = new TextBlock
            {
                Text = content,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(3),
                FontWeight = isHeader ? FontWeights.Bold : FontWeights.Normal,
                FontSize = isHeader ? 12 : 10 // ЗМЕНШЕНО розмір шрифту для економії місця
            };

            Brush backgroundColor;
            if (isPivot)
            {
                backgroundColor = Brushes.Yellow;
            }
            else if (isTriangleElement)
            {
                backgroundColor = Brushes.LightBlue;
            }
            else if (isHeader)
            {
                backgroundColor = Brushes.LightGray;
            }
            else
            {
                backgroundColor = Brushes.White;
            }

            var border = new Border
            {
                Child = textBlock,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                MinWidth = 65, // ЗМЕНШЕНО з 70 до 65
                MinHeight = 22, // ЗМЕНШЕНО з 25 до 22
                Background = backgroundColor
            };

            Grid.SetRow(border, row);
            Grid.SetColumn(border, col);
            gridTable.Children.Add(border);
        }

        private void CreateTableCell(string content, int row, int col, bool isHeader, bool isPivot = false)
        {
            CreateTableCellWithTriangle(content, row, col, isHeader, isPivot, false);
        }

        // Решта методів залишаються без змін...
        private double GetObjectiveCoefficient(SimplexTable table, int variableIndex)
        {
            if (table?.Table == null)
                return 0;

            int lastRow = table.Table.GetLength(0) - 1;
            int totalVariables = table.Table.GetLength(1) - 1;

            if (variableIndex < 0 || variableIndex >= totalVariables)
                return 0;

            double tableValue = table.Table[lastRow, variableIndex];

            if (variableIndex < table.OriginalVarsCount)
            {
                return -tableValue;
            }
            else
            {
                return 0;
            }
        }

        private double GetBasicVariableCoefficient(SimplexTable table, string basicVariable)
        {
            if (string.IsNullOrEmpty(basicVariable) || !basicVariable.StartsWith("x"))
                return 0;

            if (int.TryParse(basicVariable.Substring(1), out int varNumber))
            {
                int varIndex = varNumber - 1;

                if (varIndex < table.OriginalVarsCount)
                {
                    return GetObjectiveCoefficient(table, varIndex);
                }
                else
                {
                    return 0;
                }
            }

            return 0;
        }

        private string GetRatioText(SimplexTable table, int row)
        {
            if (table.PivotColumn < 0 || table.PivotColumn >= table.Table.GetLength(1) - 1)
                return "-";

            double denominator = table.Table[row, table.PivotColumn];
            if (Math.Abs(denominator) < 1e-10)
                return "-";

            double numerator = table.Table[row, table.Table.GetLength(1) - 1];
            if (denominator <= 0)
                return "-";

            double ratio = numerator / denominator;
            return $"{numerator:F1}/{denominator:F1}={ratio:F1}";
        }

        private void ShowError(string message)
        {
            gridTable.Children.Clear();
            gridTable.RowDefinitions.Clear();
            gridTable.ColumnDefinitions.Clear();

            gridTable.RowDefinitions.Add(new RowDefinition());
            gridTable.ColumnDefinitions.Add(new ColumnDefinition());

            CreateTableCell(message, 0, 0, true);
        }

        public void ClearUI()
        {
            pnlObjective.Children.Clear();
            pnlConstraints.Children.Clear();
            pnlResults.Children.Clear();
            gridTable.Children.Clear();
            gridTable.RowDefinitions.Clear();
            gridTable.ColumnDefinitions.Clear();
            cmbTables.Items.Clear();

            objectiveTextBoxes.Clear();
            constraintTextBoxes.Clear();
            rhsTextBoxes.Clear();
            constraintTypeComboBoxes.Clear(); // ДОДАНО
        }
    }
}