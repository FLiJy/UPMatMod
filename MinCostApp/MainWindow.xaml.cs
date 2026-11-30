using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MinCostApp
{
    public partial class MainWindow : Window
    {
        private const int Rows = 3;
        private const int Cols = 5;

        private readonly TextBox[,] _costBoxes = new TextBox[Rows, Cols];
        private readonly TextBox[] _supplyBoxes = new TextBox[Rows];
        private readonly TextBox[] _demandBoxes = new TextBox[Cols];
        private readonly Border[,] _resultBorders = new Border[Rows, Cols];
        private readonly TextBlock[,] _resultTexts = new TextBlock[Rows, Cols];

        public MainWindow()
        {
            InitializeComponent();
            InitializeDynamicCells();
            LoadVariant20Data();
        }

        private void InitializeDynamicCells()
        {
            for (int i = 0; i < Rows; i++)
            {
                for (int j = 0; j < Cols; j++)
                {
                    var tb = new TextBox { Margin = new Thickness(2) };
                    Grid.SetRow(tb, i + 1);
                    Grid.SetColumn(tb, j + 1);
                    InputGrid.Children.Add(tb);
                    _costBoxes[i, j] = tb;

                    var resText = new TextBlock
                    {
                        Text = "0",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        FontSize = 13
                    };
                    var border = new Border
                    {
                        Margin = new Thickness(2),
                        BorderBrush = Brushes.LightGray,
                        BorderThickness = new Thickness(1),
                        Background = Brushes.White,
                        Child = resText
                    };
                    Grid.SetRow(border, i + 1);
                    Grid.SetColumn(border, j + 1);
                    ResultGrid.Children.Add(border);
                    _resultBorders[i, j] = border;
                    _resultTexts[i, j] = resText;
                }

                var supTb = new TextBox
                {
                    Margin = new Thickness(4, 2, 2, 2),
                    Background = new SolidColorBrush(Color.FromRgb(235, 241, 248)),
                    FontWeight = FontWeights.Bold
                };
                Grid.SetRow(supTb, i + 1);
                Grid.SetColumn(supTb, Cols + 1);
                InputGrid.Children.Add(supTb);
                _supplyBoxes[i] = supTb;
            }

            for (int j = 0; j < Cols; j++)
            {
                var demTb = new TextBox
                {
                    Margin = new Thickness(2, 4, 2, 2),
                    Background = new SolidColorBrush(Color.FromRgb(235, 241, 248)),
                    FontWeight = FontWeights.Bold
                };
                Grid.SetRow(demTb, Rows + 1);
                Grid.SetColumn(demTb, j + 1);
                InputGrid.Children.Add(demTb);
                _demandBoxes[j] = demTb;
            }
        }

        private void LoadVariant20Data()
        {
            int[,] defaultCosts =
            {
                { 28, 27, 18, 27, 24 },
                { 18, 26, 27, 32, 21 },
                { 27, 33, 23, 31, 34 }
            };
            int[] defaultSupply = { 230, 250, 170 };
            int[] defaultDemand = { 140, 90, 160, 110, 150 };

            for (int i = 0; i < Rows; i++)
            {
                _supplyBoxes[i].Text = defaultSupply[i].ToString();
                for (int j = 0; j < Cols; j++)
                {
                    _costBoxes[i, j].Text = defaultCosts[i, j].ToString();
                }
            }

            for (int j = 0; j < Cols; j++)
            {
                _demandBoxes[j].Text = defaultDemand[j].ToString();
            }

            TxtStatus.Text = "Загружены исходные данные для Варианта 20.";
        }

        private void BtnLoadVariant20_Click(object sender, RoutedEventArgs e)
        {
            LoadVariant20Data();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            for (int i = 0; i < Rows; i++)
            {
                _supplyBoxes[i].Text = "";
                for (int j = 0; j < Cols; j++)
                {
                    _costBoxes[i, j].Text = "";
                    _resultTexts[i, j].Text = "0";
                    _resultTexts[i, j].FontWeight = FontWeights.Normal;
                    _resultBorders[i, j].Background = Brushes.White;
                }
            }
            for (int j = 0; j < Cols; j++)
                _demandBoxes[j].Text = "";

            TxtLog.Clear();
            LblTotalCost.Text = "Суммарные издержки (F): —";
            LblBasisCount.Text = "Занятых клеток: — (норма m + n - 1 = 7)";
            LblBalance.Text = "Баланс модели: —";
            TxtStatus.Text = "Поля очищены.";
        }

        private void BtnCalculate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int[,] costs = new int[Rows, Cols];
                int[] supply = new int[Rows];
                int[] demand = new int[Cols];

                for (int i = 0; i < Rows; i++)
                {
                    if (!int.TryParse(_supplyBoxes[i].Text, out supply[i]) || supply[i] < 0)
                        throw new Exception($"Некорректный запас у поставщика A{i + 1}.");

                    for (int j = 0; j < Cols; j++)
                    {
                        if (!int.TryParse(_costBoxes[i, j].Text, out costs[i, j]) || costs[i, j] < 0)
                            throw new Exception($"Некорректный тариф в клетке (A{i + 1}, B{j + 1}).");
                    }
                }

                for (int j = 0; j < Cols; j++)
                {
                    if (!int.TryParse(_demandBoxes[j].Text, out demand[j]) || demand[j] < 0)
                        throw new Exception($"Некорректная потребность у потребителя B{j + 1}.");
                }

                int totalSupply = supply.Sum();
                int totalDemand = demand.Sum();
                if (totalSupply != totalDemand)
                {
                    MessageBox.Show($"Задача не сбалансирована! Сумма запасов ({totalSupply}) != сумме потребностей ({totalDemand}).",
                        "Ошибка баланса", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Алгоритм метода минимальных элементов
                int[,] plan = new int[Rows, Cols];
                int[] remSupply = (int[])supply.Clone();
                int[] remDemand = (int[])demand.Clone();
                bool[] rowClosed = new bool[Rows];
                bool[] colClosed = new bool[Cols];

                int step = 1;
                var log = new StringBuilder();

                while (rowClosed.Any(x => !x) && colClosed.Any(x => !x))
                {
                    int minCost = int.MaxValue;
                    int bestR = -1, bestC = -1;

                    for (int i = 0; i < Rows; i++)
                    {
                        if (rowClosed[i]) continue;
                        for (int j = 0; j < Cols; j++)
                        {
                            if (colClosed[j]) continue;
                            if (costs[i, j] < minCost)
                            {
                                minCost = costs[i, j];
                                bestR = i;
                                bestC = j;
                            }
                        }
                    }

                    int qty = Math.Min(remSupply[bestR], remDemand[bestC]);
                    plan[bestR, bestC] = qty;
                    remSupply[bestR] -= qty;
                    remDemand[bestC] -= qty;

                    log.AppendLine($"Шаг {step++}: мин. тариф D[{bestR + 1},{bestC + 1}]={minCost} -> (A{bestR + 1}, B{bestC + 1}) = {qty} т. " +
                                   $"[ост. A{bestR + 1}={remSupply[bestR]}, ост. B{bestC + 1}={remDemand[bestC]}]");

                    if (remSupply[bestR] == 0 && remDemand[bestC] == 0)
                    {
                        if (rowClosed.Count(x => !x) > 1)
                            rowClosed[bestR] = true;
                        else
                            colClosed[bestC] = true;
                    }
                    else if (remSupply[bestR] == 0)
                    {
                        rowClosed[bestR] = true;
                    }
                    else
                    {
                        colClosed[bestC] = true;
                    }
                }

                long totalCost = 0;
                int basisCount = 0;

                for (int i = 0; i < Rows; i++)
                {
                    for (int j = 0; j < Cols; j++)
                    {
                        int val = plan[i, j];
                        _resultTexts[i, j].Text = val.ToString();
                        if (val > 0)
                        {
                            totalCost += (long)val * costs[i, j];
                            basisCount++;
                            _resultTexts[i, j].FontWeight = FontWeights.Bold;
                            _resultBorders[i, j].Background = new SolidColorBrush(Color.FromRgb(226, 239, 218));
                        }
                        else
                        {
                            _resultTexts[i, j].FontWeight = FontWeights.Normal;
                            _resultBorders[i, j].Background = Brushes.White;
                        }
                    }
                }

                TxtLog.Text = log.ToString();
                LblTotalCost.Text = $"Суммарные издержки (F): {totalCost:N0} усл. ед.";
                string degNote = basisCount == (Rows + Cols - 1) ? "невырожденный" : "вырожденный";
                LblBasisCount.Text = $"Занятых клеток: {basisCount} из {Rows + Cols - 1} ({degNote})";
                LblBalance.Text = $"Баланс модели: закрытая ({totalSupply} = {totalDemand})";
                TxtStatus.Text = "Расчет методом минимальных элементов успешно выполнен.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
