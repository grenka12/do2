using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SimplexMethodWPF.Models;
using SimplexMethodWPF.Services;

namespace SimplexMethodWPF
{
    public partial class MainWindow : Window
    {
        private UIManager uiManager;
        private FileManager fileManager;
        private SimplexSolver solver;
        private SimplexResult result;
        private string[] currentConstraintTypes; // ДОДАНО для збереження типів обмежень

        public MainWindow()
        {
            InitializeComponent();
            InitializeServices();
        }

        private void InitializeServices()
        {
            uiManager = new UIManager(pnlObjective, pnlConstraints, pnlResults, gridTable, cmbTables, chkMaximization);
            fileManager = new FileManager();
            solver = new SimplexSolver();
        }

        private void LoadFromFile_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var openFileDialog = new OpenFileDialog
                {
                    Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                    Title = "Оберіть файл з даними"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    var data = fileManager.LoadFromFile(openFileDialog.FileName);

                    // Встановлення параметрів
                    txtVariablesCount.Text = data.VariablesCount.ToString();
                    txtConstraintsCount.Text = data.ConstraintsCount.ToString();
                    chkMaximization.IsChecked = data.IsMaximization;

                    // ДОДАНО: Збереження типів обмежень
                    currentConstraintTypes = data.ConstraintTypes;

                    // Створення інтерфейсу
                    uiManager.CreateObjectivePanel(data.VariablesCount);
                    uiManager.CreateConstraintsPanel(data.VariablesCount, data.ConstraintsCount);

                    // Завантаження даних
                    uiManager.LoadDataToUI(data);

                    grpObjective.Visibility = Visibility.Visible;
                    grpConstraints.Visibility = Visibility.Visible;
                    btnSolve.IsEnabled = true;

                    MessageBox.Show("Дані успішно завантажено з файлу!", "Успіх",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при завантаженні файлу: {ex.Message}", "Помилка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveExample_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Text files (*.txt)|*.txt",
                    Title = "Зберегти приклад файлу",
                    FileName = "simplex_example.txt"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    fileManager.SaveExampleFile(saveFileDialog.FileName);
                    MessageBox.Show("Приклад файлу збережено!", "Успіх");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при збереженні: {ex.Message}", "Помилка");
            }
        }

        private void CreateInputs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int variablesCount = int.Parse(txtVariablesCount.Text);
                int constraintsCount = int.Parse(txtConstraintsCount.Text);

                if (variablesCount <= 0 || constraintsCount <= 0)
                {
                    MessageBox.Show("Кількість змінних та обмежень повинна бути більше 0", "Помилка");
                    return;
                }

                // ДОДАНО: Ініціалізація типів обмежень за замовчуванням
                currentConstraintTypes = new string[constraintsCount];
                for (int i = 0; i < constraintsCount; i++)
                {
                    currentConstraintTypes[i] = "≤"; // За замовчуванням ≤
                }

                uiManager.CreateObjectivePanel(variablesCount);
                uiManager.CreateConstraintsPanel(variablesCount, constraintsCount);

                grpObjective.Visibility = Visibility.Visible;
                grpConstraints.Visibility = Visibility.Visible;
                btnSolve.IsEnabled = true;
            }
            catch
            {
                MessageBox.Show("Введіть коректні числа", "Помилка");
            }
        }

        private void Solve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var (objective, constraints, rhs) = uiManager.GetInputData();

                // ВИПРАВЛЕННЯ: Отримуємо типи обмежень з UI
                string[] constraintTypes = uiManager.GetConstraintTypes();

                // Перевірка на від'ємні праві частини тільки для ≤
                for (int i = 0; i < rhs.Length; i++)
                {
                    if (constraintTypes[i] == "≤" && rhs[i] < 0)
                    {
                        MessageBox.Show($"Права частина обмеження {i + 1} (≤) не може бути від'ємною", "Помилка");
                        return;
                    }
                }

                result = solver.Solve(objective, constraints, rhs, constraintTypes, chkMaximization.IsChecked == true);

                uiManager.DisplayResults(result);
                tabResults.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при розв'язанні: {ex.Message}", "Помилка");
            }
        }

        private void TableSelection_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (cmbTables.SelectedIndex >= 0 && result != null &&
                cmbTables.SelectedIndex < result.Tables.Count)
            {
                uiManager.DisplayTable(result.Tables[cmbTables.SelectedIndex]);
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            uiManager.ClearUI();

            // Приховування панелей
            grpObjective.Visibility = Visibility.Collapsed;
            grpConstraints.Visibility = Visibility.Collapsed;
            tabResults.Visibility = Visibility.Collapsed;

            // Скидання значень
            txtVariablesCount.Text = "2";
            txtConstraintsCount.Text = "2";
            chkMaximization.IsChecked = true;
            btnSolve.IsEnabled = false;
            result = null;
            currentConstraintTypes = null; // ДОДАНО: Скидання типів обмежень
        }
    }
}