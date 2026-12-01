using System;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace MinCostApp
{
    public partial class MainWindow : Window
    {
        private const int Rows = 3;
        private const int Cols = 5;
        private const string MethodDisplayName = "Метод минимальных элементов";
        private const string DefaultExportFileName = "Опорный_план_Минимальные_элементы_Вариант20.xls";

        private readonly TextBox[,] _costBoxes = new TextBox[Rows, Cols];
        private readonly TextBox[] _supplyBoxes = new TextBox[Rows];
        private readonly TextBox[] _demandBoxes = new TextBox[Cols];
        private readonly Border[,] _resultBorders = new Border[Rows, Cols];
        private readonly TextBlock[,] _resultTexts = new TextBlock[Rows, Cols];

        private int[,] _lastCosts;
        private int[] _lastSupply;
        private int[] _lastDemand;
        private int[,] _lastPlan;
        private long _lastTotalCost;
        private int _lastBasisCount;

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
                    TextBox tb = new TextBox();
                    tb.Margin = new Thickness(2);
                    Grid.SetRow(tb, i + 1);
                    Grid.SetColumn(tb, j + 1);
                    InputGrid.Children.Add(tb);
                    _costBoxes[i, j] = tb;

                    TextBlock resText = new TextBlock();
                    resText.Text = "0";
                    resText.HorizontalAlignment = HorizontalAlignment.Center;
                    resText.VerticalAlignment = VerticalAlignment.Center;
                    resText.FontSize = 13;

                    Border border = new Border();
                    border.Margin = new Thickness(2);
                    border.BorderBrush = Brushes.LightGray;
                    border.BorderThickness = new Thickness(1);
                    border.Background = Brushes.White;
                    border.Child = resText;

                    Grid.SetRow(border, i + 1);
                    Grid.SetColumn(border, j + 1);
                    ResultGrid.Children.Add(border);
                    _resultBorders[i, j] = border;
                    _resultTexts[i, j] = resText;
                }

                TextBox supTb = new TextBox();
                supTb.Margin = new Thickness(4, 2, 2, 2);
                supTb.Background = new SolidColorBrush(Color.FromRgb(235, 241, 248));
                supTb.FontWeight = FontWeights.Bold;
                Grid.SetRow(supTb, i + 1);
                Grid.SetColumn(supTb, Cols + 1);
                InputGrid.Children.Add(supTb);
                _supplyBoxes[i] = supTb;
            }

            for (int j = 0; j < Cols; j++)
            {
                TextBox demTb = new TextBox();
                demTb.Margin = new Thickness(2, 4, 2, 2);
                demTb.Background = new SolidColorBrush(Color.FromRgb(235, 241, 248));
                demTb.FontWeight = FontWeights.Bold;
                Grid.SetRow(demTb, Rows + 1);
                Grid.SetColumn(demTb, j + 1);
                InputGrid.Children.Add(demTb);
                _demandBoxes[j] = demTb;
            }
        }

        private void LoadVariant20Data()
        {
            int[,] defaultCosts = new int[,]
            {
                { 28, 27, 18, 27, 24 },
                { 18, 26, 27, 32, 21 },
                { 27, 33, 23, 31, 34 }
            };
            int[] defaultSupply = new int[] { 230, 250, 170 };
            int[] defaultDemand = new int[] { 140, 90, 160, 110, 150 };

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

            _lastPlan = null;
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
                        throw new Exception("Некорректный запас у поставщика A" + (i + 1) + ".");

                    for (int j = 0; j < Cols; j++)
                    {
                        if (!int.TryParse(_costBoxes[i, j].Text, out costs[i, j]) || costs[i, j] < 0)
                            throw new Exception("Некорректный тариф в клетке (A" + (i + 1) + ", B" + (j + 1) + ").");
                    }
                }

                for (int j = 0; j < Cols; j++)
                {
                    if (!int.TryParse(_demandBoxes[j].Text, out demand[j]) || demand[j] < 0)
                        throw new Exception("Некорректная потребность у потребителя B" + (j + 1) + ".");
                }

                int totalSupply = supply.Sum();
                int totalDemand = demand.Sum();
                if (totalSupply != totalDemand)
                {
                    MessageBox.Show("Задача не сбалансирована! Сумма запасов (" + totalSupply + ") != сумме потребностей (" + totalDemand + ").",
                        "Ошибка баланса", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int[,] plan = new int[Rows, Cols];
                int[] remSupply = (int[])supply.Clone();
                int[] remDemand = (int[])demand.Clone();
                bool[] rowClosed = new bool[Rows];
                bool[] colClosed = new bool[Cols];

                int step = 1;
                StringBuilder log = new StringBuilder();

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

                    log.AppendLine("Шаг " + (step++) + ": мин. тариф D[" + (bestR + 1) + "," + (bestC + 1) + "]=" + minCost + " -> (A" + (bestR + 1) + ", B" + (bestC + 1) + ") = " + qty + " т. " +
                                   "[ост. A" + (bestR + 1) + "=" + remSupply[bestR] + ", ост. B" + (bestC + 1) + "=" + remDemand[bestC] + "]");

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

                _lastCosts = costs;
                _lastSupply = supply;
                _lastDemand = demand;
                _lastPlan = plan;
                _lastTotalCost = totalCost;
                _lastBasisCount = basisCount;

                TxtLog.Text = log.ToString();
                LblTotalCost.Text = "Суммарные издержки (F): " + totalCost.ToString("N0") + " усл. ед.";
                string degNote = basisCount == (Rows + Cols - 1) ? "невырожденный" : "вырожденный";
                LblBasisCount.Text = "Занятых клеток: " + basisCount + " из " + (Rows + Cols - 1) + " (" + degNote + ")";
                LblBalance.Text = "Баланс модели: закрытая (" + totalSupply + " = " + totalDemand + ")";
                TxtStatus.Text = "Расчет методом минимальных элементов выполнен. Доступен экспорт в Excel.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (_lastPlan == null || _lastCosts == null || _lastSupply == null || _lastDemand == null)
            {
                MessageBox.Show("Сначала выполните расчет опорного плана (нажмите «Рассчитать план»).",
                    "Нет данных для экспорта", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Title = "Сохранить результат в Excel";
            dialog.Filter = "Файл Excel (*.xls)|*.xls|Таблица Excel XML (*.xml)|*.xml|CSV (разделители - точка с запятой) (*.csv)|*.csv";
            dialog.FileName = DefaultExportFileName;

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                string ext = Path.GetExtension(dialog.FileName).ToLowerInvariant();
                if (ext == ".csv")
                {
                    ExportToCsv(dialog.FileName);
                }
                else
                {
                    ExportToSpreadsheetXml(dialog.FileName);
                }

                TxtStatus.Text = "Результат успешно экспортирован в файл: " + dialog.FileName;
                MessageBox.Show("Файл успешно сохранен:\n" + dialog.FileName,
                    "Экспорт в Excel завершен", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при экспорте файла:\n" + ex.Message,
                    "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportToCsv(string filePath)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Транспортная задача — " + MethodDisplayName);
            sb.AppendLine();
            sb.AppendLine("1. Исходная матрица тарифов, запасов и потребностей");
            sb.AppendLine("Поставщики \\ Потребители;B1;B2;B3;B4;B5;Запасы");
            for (int i = 0; i < Rows; i++)
            {
                sb.Append("A" + (i + 1) + ";");
                for (int j = 0; j < Cols; j++)
                    sb.Append(_lastCosts[i, j] + ";");
                sb.AppendLine(_lastSupply[i].ToString());
            }
            sb.Append("Потребности;");
            for (int j = 0; j < Cols; j++)
                sb.Append(_lastDemand[j] + ";");
            sb.AppendLine(_lastSupply.Sum().ToString());

            sb.AppendLine();
            sb.AppendLine("2. Опорный план перевозок (X_ij)");
            sb.AppendLine("Поставщики \\ Потребители;B1;B2;B3;B4;B5;Итого");
            for (int i = 0; i < Rows; i++)
            {
                int rowSum = 0;
                sb.Append("A" + (i + 1) + ";");
                for (int j = 0; j < Cols; j++)
                {
                    int v = _lastPlan[i, j];
                    rowSum += v;
                    sb.Append(v + ";");
                }
                sb.AppendLine(rowSum.ToString());
            }
            sb.AppendLine();
            sb.AppendLine("Суммарные транспортные издержки (F);" + _lastTotalCost);
            sb.AppendLine("Занятых базисных клеток;" + _lastBasisCount);

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        private string EscapeXml(string s)
        {
            string escaped = SecurityElement.Escape(s);
            return escaped ?? string.Empty;
        }

        private void ExportToSpreadsheetXml(string filePath)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
            sb.AppendLine("          xmlns:o=\"urn:schemas-microsoft-com:office:office\"");
            sb.AppendLine("          xmlns:x=\"urn:schemas-microsoft-com:office:excel\"");
            sb.AppendLine("          xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");

            sb.AppendLine("  <Styles>");
            sb.AppendLine("    <Style ss:ID=\"Default\" ss:Name=\"Normal\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"Title\"><Font ss:FontName=\"Calibri\" ss:Size=\"13\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#1F4E78\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"Header\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#335C67\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"SubHeader\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#1F4E78\"/><Interior ss:Color=\"#D9E1F2\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"Cell\"><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"ActiveCell\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#1B5E20\"/><Interior ss:Color=\"#E2EFDA\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"Total\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\"/><Interior ss:Color=\"#F2F4F8\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"2\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("  </Styles>");

            sb.AppendLine("  <Worksheet ss:Name=\"Опорный план\">");
            sb.AppendLine("    <Table>");
            sb.AppendLine("      <Column ss:Width=\"165\"/>");
            for (int c = 0; c < 6; c++)
                sb.AppendLine("      <Column ss:Width=\"85\"/>");

            sb.AppendLine("      <Row ss:Height=\"26\">");
            sb.AppendLine("        <Cell ss:MergeAcross=\"6\" ss:StyleID=\"Title\"><Data ss:Type=\"String\">" + EscapeXml(MethodDisplayName) + " — Вариант 20</Data></Cell>");
            sb.AppendLine("      </Row>");
            sb.AppendLine("      <Row/>");

            sb.AppendLine("      <Row ss:Height=\"22\">");
            string[] headers1 = new string[] { "Поставщики \\ Потребители", "B1", "B2", "B3", "B4", "B5", "Запасы (a_i)" };
            foreach (string h in headers1)
                sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">" + EscapeXml(h) + "</Data></Cell>");
            sb.AppendLine("      </Row>");

            for (int i = 0; i < Rows; i++)
            {
                sb.AppendLine("      <Row ss:Height=\"20\">");
                sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">A" + (i + 1) + "</Data></Cell>");
                for (int j = 0; j < Cols; j++)
                    sb.AppendLine("        <Cell ss:StyleID=\"Cell\"><Data ss:Type=\"Number\">" + _lastCosts[i, j] + "</Data></Cell>");
                sb.AppendLine("        <Cell ss:StyleID=\"Total\"><Data ss:Type=\"Number\">" + _lastSupply[i] + "</Data></Cell>");
                sb.AppendLine("      </Row>");
            }

            sb.AppendLine("      <Row ss:Height=\"20\">");
            sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">Потребности (b_j)</Data></Cell>");
            for (int j = 0; j < Cols; j++)
                sb.AppendLine("        <Cell ss:StyleID=\"Total\"><Data ss:Type=\"Number\">" + _lastDemand[j] + "</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"ActiveCell\" ss:Formula=\"=SUM(R[-3]C:R[-1]C)\"><Data ss:Type=\"Number\">0</Data></Cell>");
            sb.AppendLine("      </Row>");
            sb.AppendLine("      <Row/>");

            sb.AppendLine("      <Row ss:Height=\"22\">");
            string[] headers2 = new string[] { "Опорный план (X_ij)", "B1", "B2", "B3", "B4", "B5", "Итого отгружено" };
            foreach (string h in headers2)
                sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">" + EscapeXml(h) + "</Data></Cell>");
            sb.AppendLine("      </Row>");

            for (int i = 0; i < Rows; i++)
            {
                sb.AppendLine("      <Row ss:Height=\"20\">");
                sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">A" + (i + 1) + "</Data></Cell>");
                for (int j = 0; j < Cols; j++)
                {
                    int val = _lastPlan[i, j];
                    string st = val > 0 ? "ActiveCell" : "Cell";
                    sb.AppendLine("        <Cell ss:StyleID=\"" + st + "\"><Data ss:Type=\"Number\">" + val + "</Data></Cell>");
                }
                sb.AppendLine("        <Cell ss:StyleID=\"Total\" ss:Formula=\"=SUM(RC[-5]:RC[-1])\"><Data ss:Type=\"Number\">0</Data></Cell>");
                sb.AppendLine("      </Row>");
            }

            sb.AppendLine("      <Row ss:Height=\"20\">");
            sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">Итого получено</Data></Cell>");
            for (int j = 0; j < Cols; j++)
                sb.AppendLine("        <Cell ss:StyleID=\"Total\" ss:Formula=\"=SUM(R[-3]C:R[-1]C)\"><Data ss:Type=\"Number\">0</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"Total\" ss:Formula=\"=SUM(R[-3]C:R[-1]C)\"><Data ss:Type=\"Number\">0</Data></Cell>");
            sb.AppendLine("      </Row>");
            sb.AppendLine("      <Row/>");

            sb.AppendLine("      <Row ss:Height=\"22\">");
            sb.AppendLine("        <Cell ss:MergeAcross=\"5\" ss:StyleID=\"ActiveCell\"><Data ss:Type=\"String\">Суммарные транспортные издержки (F, усл. ед.):</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"ActiveCell\" ss:Formula=\"=SUMPRODUCT(R[-11]C[-5]:R[-9]C[-1],R[-5]C[-5]:R[-3]C[-1])\"><Data ss:Type=\"Number\">" + _lastTotalCost + "</Data></Cell>");
            sb.AppendLine("      </Row>");
            sb.AppendLine("      <Row ss:Height=\"20\">");
            sb.AppendLine("        <Cell ss:MergeAcross=\"5\" ss:StyleID=\"Cell\"><Data ss:Type=\"String\">Число занятых базисных клеток:</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"Total\"><Data ss:Type=\"Number\">" + _lastBasisCount + "</Data></Cell>");
            sb.AppendLine("      </Row>");

            sb.AppendLine("      <Row/>");
            sb.AppendLine("      <Row ss:Height=\"20\">");
            sb.AppendLine("        <Cell ss:MergeAcross=\"6\" ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">Протокол пошагового распределения</Data></Cell>");
            sb.AppendLine("      </Row>");
            string[] logLines = TxtLog.Text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in logLines)
            {
                sb.AppendLine("      <Row>");
                sb.AppendLine("        <Cell ss:MergeAcross=\"6\"><Data ss:Type=\"String\">" + EscapeXml(line) + "</Data></Cell>");
                sb.AppendLine("      </Row>");
            }

            sb.AppendLine("    </Table>");
            sb.AppendLine("  </Worksheet>");
            sb.AppendLine("</Workbook>");

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

    }
}
