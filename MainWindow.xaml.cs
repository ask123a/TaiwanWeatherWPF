using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;
using TaiwanWeatherWPF.Models;
using TaiwanWeatherWPF.Services;

namespace TaiwanWeatherWPF
{
    public partial class MainWindow : Window
    {
        private readonly WeatherService _weatherService = new();
        private List<CityWeatherViewModel> _allCities = new();
        private List<CityWeatherViewModel> _filteredCities = new();

        public MainWindow()
        {
            InitializeComponent();
            // 啟動時先載入內建範例資料，方便立即預覽介面與圖表
            LoadSampleData();
        }

        private async void FetchApiButton_Click(object sender, RoutedEventArgs e)
        {
            string apiKey = ApiKeyTextBox.Text.Trim();
            if (string.IsNullOrEmpty(apiKey))
            {
                MessageBox.Show(
                    "請先在上方輸入框貼上中央氣象署 Open Data 授權碼 (API Key)。\n\n免費申請網址：https://opendata.cwa.gov.tw/",
                    "需要 API 授權碼",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            try
            {
                FetchApiButton.IsEnabled = false;
                StatusTextBlock.Text = "正在從政府開放資料平台讀取即時天氣資料...";

                _allCities = await _weatherService.FetchFromCwaApiAsync(apiKey);
                ApplyFilter();

                if (_filteredCities.Count > 0)
                {
                    WeatherDataGrid.SelectedIndex = 0;
                }

                StatusTextBlock.Text = $"✅ 已即時載入中央氣象署資料（共 {_allCities.Count} 縣市）｜更新時間：{DateTime.Now:yyyy/MM/dd HH:mm:ss}";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = "❌ API 讀取失敗";
                MessageBox.Show($"讀取即時資料時發生錯誤：\n{ex.Message}", "連線錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                FetchApiButton.IsEnabled = true;
            }
        }

        private void LoadSampleButton_Click(object sender, RoutedEventArgs e)
        {
            LoadSampleData();
        }

        private void LoadSampleData()
        {
            _allCities = _weatherService.GetSampleData();
            ApplyFilter();

            if (_filteredCities.Count > 0)
            {
                WeatherDataGrid.SelectedIndex = 0;
            }

            StatusTextBlock.Text = $"📋 目前為離線範例資料模式（共 {_allCities.Count} 縣市）｜輸入氣象署 API 授權碼即可切換即時資料";
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (_allCities.Count == 0) return;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string keyword = SearchTextBox?.Text?.Trim() ?? string.Empty;
            int rainFilterIdx = RainFilterComboBox?.SelectedIndex ?? 0;

            IEnumerable<CityWeatherViewModel> query = _allCities;

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(c => c.CityName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                      || c.CurrentWx.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            query = rainFilterIdx switch
            {
                1 => query.Where(c => c.CurrentPoP >= 30),
                2 => query.Where(c => c.CurrentPoP >= 60),
                3 => query.Where(c => c.CurrentPoP < 30),
                _ => query
            };

            _filteredCities = query.ToList();
            WeatherDataGrid.ItemsSource = _filteredCities;

            UpdateSelectedCountAndPopChart();
        }

        private void WeatherDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WeatherDataGrid.SelectedItem is CityWeatherViewModel selectedCity)
            {
                UpdateCityDetailAndTempChart(selectedCity);
            }
        }

        private void RowCheckBox_Click(object sender, RoutedEventArgs e)
        {
            UpdateSelectedCountAndPopChart();
        }

        private void SelectAllButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var city in _filteredCities)
            {
                city.IsSelected = true;
            }
            UpdateSelectedCountAndPopChart();
        }

        private void ClearSelectionButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var city in _allCities)
            {
                city.IsSelected = false;
            }
            UpdateSelectedCountAndPopChart();
        }

        /// <summary>
        /// 更新右側智慧穿搭建議與「未來 36 小時溫度趨勢折線圖」(OxyPlot)
        /// </summary>
        private void UpdateCityDetailAndTempChart(CityWeatherViewModel city)
        {
            SelectedCityTitle.Text = $"{city.CityName} — {city.CurrentWx} ({city.CurrentTempRange})";
            SelectedTimeText.Text = $"預報時段：{city.CurrentTimeRange}";
            OutfitAdviceText.Text = city.OutfitAdvice;
            RainAlertText.Text = city.RainAlert;

            var model = new PlotModel
            {
                Title = $"{city.CityName} 未來 36 小時氣溫趨勢 (°C)",
                TitleFontSize = 13,
                PlotAreaBorderColor = OxyColors.LightGray
            };

            model.Legends.Add(new Legend
            {
                LegendPosition = LegendPosition.TopRight,
                LegendOrientation = LegendOrientation.Horizontal,
                LegendBackground = OxyColor.FromAColor(220, OxyColors.White),
                LegendBorder = OxyColors.LightGray
            });

            var categoryAxis = new CategoryAxis
            {
                Position = AxisPosition.Bottom,
                Title = "預報起始時間"
            };

            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "溫度 (°C)",
                MajorGridlineStyle = LineStyle.Dash,
                MajorGridlineColor = OxyColor.FromRgb(226, 232, 240),
                MinimumPadding = 0.15,
                MaximumPadding = 0.2
            };

            var maxSeries = new LineSeries
            {
                Title = "最高溫",
                Color = OxyColor.FromRgb(239, 68, 68),
                MarkerType = MarkerType.Circle,
                MarkerSize = 5,
                MarkerFill = OxyColor.FromRgb(239, 68, 68),
                StrokeThickness = 2.5
            };

            var minSeries = new LineSeries
            {
                Title = "最低溫",
                Color = OxyColor.FromRgb(37, 99, 235),
                MarkerType = MarkerType.Square,
                MarkerSize = 5,
                MarkerFill = OxyColor.FromRgb(37, 99, 235),
                StrokeThickness = 2.5
            };

            for (int i = 0; i < city.Periods.Count; i++)
            {
                categoryAxis.Labels.Add(city.Periods[i].ShortLabel);
                maxSeries.Points.Add(new DataPoint(i, city.Periods[i].MaxT));
                minSeries.Points.Add(new DataPoint(i, city.Periods[i].MinT));
            }

            model.Axes.Add(categoryAxis);
            model.Axes.Add(valueAxis);
            model.Series.Add(maxSeries);
            model.Series.Add(minSeries);

            TempPlotView.Model = model;
        }

        /// <summary>
        /// 更新已勾選筆數與「降雨機率比較長條圖」(OxyPlot)
        /// </summary>
        private void UpdateSelectedCountAndPopChart()
        {
            var checkedCities = _allCities.Where(c => c.IsSelected).ToList();
            SelectedCountTextBlock.Text = $"已勾選匯出：{checkedCities.Count} 筆";

            var chartCities = checkedCities.Count > 0
                ? checkedCities.Take(10).ToList()
                : _filteredCities.Take(6).ToList();

            string chartTitle = checkedCities.Count > 0
                ? $"已勾選縣市降雨機率比較 (%)（顯示前 {chartCities.Count} 筆）"
                : "縣市降雨機率概覽 (%)";

            var model = new PlotModel
            {
                Title = chartTitle,
                TitleFontSize = 13,
                PlotAreaBorderColor = OxyColors.LightGray
            };

            var categoryAxis = new CategoryAxis
            {
                Position = AxisPosition.Left
            };

            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "降雨機率 (%)",
                Minimum = 0,
                Maximum = 105,
                MajorStep = 20,
                MajorGridlineStyle = LineStyle.Dash,
                MajorGridlineColor = OxyColor.FromRgb(226, 232, 240)
            };

            var barSeries = new BarSeries
            {
                LabelPlacement = LabelPlacement.Outside,
                LabelFormatString = "{0}%",
                BarWidth = 0.65
            };

            foreach (var city in chartCities.AsEnumerable().Reverse())
            {
                categoryAxis.Labels.Add(city.CityName);
                var barColor = city.CurrentPoP >= 60
                    ? OxyColor.FromRgb(37, 99, 235)
                    : city.CurrentPoP >= 30
                        ? OxyColor.FromRgb(14, 165, 233)
                        : OxyColor.FromRgb(16, 185, 129);

                barSeries.Items.Add(new BarItem { Value = city.CurrentPoP, Color = barColor });
            }

            model.Axes.Add(categoryAxis);
            model.Axes.Add(valueAxis);
            model.Series.Add(barSeries);

            PopPlotView.Model = model;
        }

        private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _allCities.Where(c => c.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("請先在左側表格勾選至少一個縣市再匯出！", "尚未勾選資料", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "匯出勾選的天氣資料 (CSV)",
                Filter = "CSV 檔案 (*.csv)|*.csv",
                FileName = $"TaiwanWeather_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _weatherService.ExportToCsv(selected, dialog.FileName);
                    MessageBox.Show($"成功匯出 {selected.Count} 筆縣市資料至：\n{dialog.FileName}", "匯出成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"匯出失敗：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportJsonButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _allCities.Where(c => c.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("請先在左側表格勾選至少一個縣市再匯出！", "尚未勾選資料", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "匯出勾選的天氣資料 (JSON)",
                Filter = "JSON 檔案 (*.json)|*.json",
                FileName = $"TaiwanWeather_{DateTime.Now:yyyyMMdd_HHmm}.json"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _weatherService.ExportToJson(selected, dialog.FileName);
                    MessageBox.Show($"成功匯出 {selected.Count} 筆縣市資料至：\n{dialog.FileName}", "匯出成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"匯出失敗：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
