using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using SimplexMethodWPF.Models;
using SimplexMethodWPF.Services;

namespace SimplexMethodWPF.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly SimplexSolver _solver;
        private readonly FileManager _fileManager;
        private int _variablesCount = 2;
        private int _constraintsCount = 2;
        private bool _isMaximization = true;
        private SimplexResult _result;
        private int _selectedTableIndex;

        public MainViewModel()
        {
            _solver = new SimplexSolver();
            _fileManager = new FileManager();

            SolveCommand = new RelayCommand(Solve, CanSolve);
            ClearCommand = new RelayCommand(Clear);
            LoadFileCommand = new RelayCommand(LoadFile);
            SaveExampleCommand = new RelayCommand(SaveExample);

            InitializeInputs();
        }

        public int VariablesCount
        {
            get => _variablesCount;
            set
            {
                if (_variablesCount != value && value > 0)
                {
                    _variablesCount = value;
                    OnPropertyChanged();
                    InitializeInputs();
                }
            }
        }

        public int ConstraintsCount
        {
            get => _constraintsCount;
            set
            {
                if (_constraintsCount != value && value > 0)
                {
                    _constraintsCount = value;
                    OnPropertyChanged();
                    InitializeInputs();
                }
            }
        }

        public bool IsMaximization
        {
            get => _isMaximization;
            set
            {
                _isMaximization = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<double> ObjectiveCoefficients { get; set; }
        public ObservableCollection<ObservableCollection<double>> ConstraintCoefficients { get; set; }
        public ObservableCollection<double> RightHandSide { get; set; }

        // ДОДАНО: Типи обмежень
        public ObservableCollection<string> ConstraintTypes { get; set; }

        // ДОДАНО: Доступні типи обмежень для ComboBox
        public List<string> AvailableConstraintTypes { get; } = new List<string> { "≤", "≥", "=" };

        public SimplexResult Result
        {
            get => _result;
            set
            {
                _result = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasResult));
                OnPropertyChanged(nameof(Tables));
                OnPropertyChanged(nameof(ErrorMessage));
                OnPropertyChanged(nameof(HasError));
                OnPropertyChanged(nameof(OptimalValue));
                OnPropertyChanged(nameof(OptimalSolution));
                SelectedTableIndex = 0;
            }
        }

        public bool HasResult => _result?.HasSolution == true;
        public bool HasError => !string.IsNullOrEmpty(_result?.ErrorMessage);
        public string ErrorMessage => _result?.ErrorMessage ?? "";
        public double OptimalValue => _result?.OptimalValue ?? 0;
        public Dictionary<string, double> OptimalSolution => _result?.OptimalSolution ?? new Dictionary<string, double>();

        public List<SimplexTable> Tables => _result?.Tables ?? new List<SimplexTable>();

        public int SelectedTableIndex
        {
            get => _selectedTableIndex;
            set
            {
                _selectedTableIndex = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedTable));
            }
        }

        public SimplexTable SelectedTable =>
            Tables.Count > 0 && _selectedTableIndex >= 0 && _selectedTableIndex < Tables.Count
                ? Tables[_selectedTableIndex]
                : null;

        public ICommand SolveCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand LoadFileCommand { get; }
        public ICommand SaveExampleCommand { get; }

        private void InitializeInputs()
        {
            ObjectiveCoefficients = new ObservableCollection<double>(
                Enumerable.Range(0, VariablesCount).Select(_ => 0.0));

            ConstraintCoefficients = new ObservableCollection<ObservableCollection<double>>();
            for (int i = 0; i < ConstraintsCount; i++)
            {
                ConstraintCoefficients.Add(new ObservableCollection<double>(
                    Enumerable.Range(0, VariablesCount).Select(_ => 0.0)));
            }

            RightHandSide = new ObservableCollection<double>(
                Enumerable.Range(0, ConstraintsCount).Select(_ => 0.0));

            // ДОДАНО: Ініціалізація типів обмежень
            ConstraintTypes = new ObservableCollection<string>(
                Enumerable.Range(0, ConstraintsCount).Select(_ => "≤"));

            OnPropertyChanged(nameof(ObjectiveCoefficients));
            OnPropertyChanged(nameof(ConstraintCoefficients));
            OnPropertyChanged(nameof(RightHandSide));
            OnPropertyChanged(nameof(ConstraintTypes));
        }

        private bool CanSolve()
        {
            return VariablesCount > 0 && ConstraintsCount > 0;
        }

        private void Solve()
        {
            try
            {
                var objective = ObjectiveCoefficients.ToArray();
                var constraints = new double[ConstraintsCount, VariablesCount];

                for (int i = 0; i < ConstraintsCount; i++)
                {
                    for (int j = 0; j < VariablesCount; j++)
                    {
                        constraints[i, j] = ConstraintCoefficients[i][j];
                    }
                }

                var rhs = RightHandSide.ToArray();
                var constraintTypes = ConstraintTypes.ToArray();

                // ВИПРАВЛЕННЯ: Перевірка на від'ємні праві частини тільки для ≤ обмежень
                for (int i = 0; i < rhs.Length; i++)
                {
                    if (constraintTypes[i] == "≤" && rhs[i] < 0)
                    {
                        Result = new SimplexResult
                        {
                            ErrorMessage = $"Права частина обмеження {i + 1} (≤) не може бути від'ємною"
                        };
                        return;
                    }
                }

                // ВИПРАВЛЕННЯ: Передаємо типи обмежень
                Result = _solver.Solve(objective, constraints, rhs, constraintTypes, IsMaximization);
            }
            catch (Exception ex)
            {
                Result = new SimplexResult
                {
                    ErrorMessage = $"Помилка: {ex.Message}"
                };
            }
        }

        private void LoadFile()
        {
            try
            {
                var openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                    Title = "Оберіть файл з даними"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    var data = _fileManager.LoadFromFile(openFileDialog.FileName);

                    // Оновлення параметрів
                    VariablesCount = data.VariablesCount;
                    ConstraintsCount = data.ConstraintsCount;
                    IsMaximization = data.IsMaximization;

                    // Ініціалізація з новими розмірами
                    InitializeInputs();

                    // Завантаження даних
                    for (int i = 0; i < Math.Min(ObjectiveCoefficients.Count, data.ObjectiveCoefficients.Length); i++)
                    {
                        ObjectiveCoefficients[i] = data.ObjectiveCoefficients[i];
                    }

                    for (int i = 0; i < Math.Min(ConstraintCoefficients.Count, data.ConstraintsCount); i++)
                    {
                        for (int j = 0; j < Math.Min(ConstraintCoefficients[i].Count, data.VariablesCount); j++)
                        {
                            ConstraintCoefficients[i][j] = data.ConstraintCoefficients[i, j];
                        }
                        RightHandSide[i] = data.RightHandSide[i];

                        // ДОДАНО: Завантаження типів обмежень
                        if (data.ConstraintTypes != null && i < data.ConstraintTypes.Length)
                        {
                            ConstraintTypes[i] = data.ConstraintTypes[i];
                        }
                    }

                    Result = new SimplexResult { ErrorMessage = "Файл успішно завантажено!" };
                }
            }
            catch (Exception ex)
            {
                Result = new SimplexResult
                {
                    ErrorMessage = $"Помилка завантаження файлу: {ex.Message}"
                };
            }
        }

        private void SaveExample()
        {
            try
            {
                var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Text files (*.txt)|*.txt",
                    Title = "Зберегти приклад файлу",
                    FileName = "simplex_example.txt"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    _fileManager.SaveExampleFile(saveFileDialog.FileName);
                    Result = new SimplexResult { ErrorMessage = "Приклад файлу збережено!" };
                }
            }
            catch (Exception ex)
            {
                Result = new SimplexResult
                {
                    ErrorMessage = $"Помилка збереження: {ex.Message}"
                };
            }
        }

        private void Clear()
        {
            Result = null;
            InitializeInputs();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object parameter) => _execute();

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
}