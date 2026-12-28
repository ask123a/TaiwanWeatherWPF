using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using TaiwanWeatherWPF.Models;

namespace TaiwanWeatherWPF.Services
{
    public class WeatherService
    {
        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        // 政府開放資料平台：中央氣象署「一般天氣預報-今明36小時天氣預報」
        private const string CwaEndpoint = "https://opendata.cwa.gov.tw/api/v1/rest/datastore/F-C0032-001";

        /// <summary>
        /// 即時呼叫中央氣象署 Open Data API 讀取全台 22 縣市 36 小時預報
        /// </summary>
        public async Task<List<CityWeatherViewModel>> FetchFromCwaApiAsync(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("請先輸入中央氣象署 Open Data 授權碼 (API Key)。");

            string url = $"{CwaEndpoint}?Authorization={Uri.EscapeDataString(apiKey.Trim())}&format=JSON";
            using HttpResponseMessage response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"API 連線失敗，狀態碼：{(int)response.StatusCode} ({response.ReasonPhrase})。請確認授權碼是否正確。");
            }

            string json = await response.Content.ReadAsStringAsync();
            var cwaData = JsonSerializer.Deserialize<CwaResponse>(json);

            if (cwaData?.Records?.Location == null || cwaData.Records.Location.Count == 0)
            {
                throw new InvalidDataException("API 回傳資料為空，請稍後再試。");
            }

            var result = new List<CityWeatherViewModel>();

            foreach (var loc in cwaData.Records.Location)
            {
                var wxSlots = loc.WeatherElement.FirstOrDefault(e => e.ElementName == "Wx")?.Time ?? new();
                var popSlots = loc.WeatherElement.FirstOrDefault(e => e.ElementName == "PoP")?.Time ?? new();
                var minTSlots = loc.WeatherElement.FirstOrDefault(e => e.ElementName == "MinT")?.Time ?? new();
                var maxTSlots = loc.WeatherElement.FirstOrDefault(e => e.ElementName == "MaxT")?.Time ?? new();
                var ciSlots = loc.WeatherElement.FirstOrDefault(e => e.ElementName == "CI")?.Time ?? new();

                int count = wxSlots.Count;
                var periods = new List<ForecastPeriod>();

                for (int i = 0; i < count; i++)
                {
                    string start = wxSlots[i].StartTime;
                    string end = wxSlots[i].EndTime;
                    string wx = wxSlots[i].Parameter?.ParameterName ?? "未知";
                    int pop = int.TryParse(i < popSlots.Count ? popSlots[i].Parameter?.ParameterName : "0", out int p) ? p : 0;
                    int minT = int.TryParse(i < minTSlots.Count ? minTSlots[i].Parameter?.ParameterName : "0", out int mn) ? mn : 0;
                    int maxT = int.TryParse(i < maxTSlots.Count ? maxTSlots[i].Parameter?.ParameterName : "0", out int mx) ? mx : 0;
                    string ci = i < ciSlots.Count ? (ciSlots[i].Parameter?.ParameterName ?? "-") : "-";

                    periods.Add(new ForecastPeriod
                    {
                        StartTime = start,
                        EndTime = end,
                        ShortLabel = FormatShortTimeLabel(start, i),
                        Wx = wx,
                        PoP = pop,
                        MinT = minT,
                        MaxT = maxT,
                        CI = ci
                    });
                }

                var vm = new CityWeatherViewModel
                {
                    CityName = loc.LocationName,
                    Periods = periods
                };

                if (periods.Count > 0)
                {
                    (vm.OutfitAdvice, vm.RainAlert) = GenerateSmartAdvice(periods[0]);
                }

                result.Add(vm);
            }

            return result;
        }

        private static string FormatShortTimeLabel(string startTime, int index)
        {
            if (DateTime.TryParse(startTime, out DateTime dt))
            {
                return dt.ToString("MM/dd HH:mm");
            }
            return $"時段 {index + 1}";
        }

        /// <summary>
        /// 創意擴充功能：依據氣溫、溫差與降雨機率產生智慧穿搭與外出建議
        /// </summary>
        public static (string OutfitAdvice, string RainAlert) GenerateSmartAdvice(ForecastPeriod period)
        {
            var tips = new List<string>();
            int avgT = (period.MinT + period.MaxT) / 2;
            int diff = period.MaxT - period.MinT;

            if (avgT <= 15)
                tips.Add("🧥 天氣偏冷，建議穿著羽絨衣、厚外套並搭配圍巾保暖。");
            else if (avgT <= 20)
                tips.Add("🧥 氣溫涼爽，建議長袖搭配防風外套或針織衫（洋蔥式穿搭）。");
            else if (avgT <= 26)
                tips.Add("👕 氣溫舒適宜人，短袖或薄長袖搭配薄外套即可。");
            else
                tips.Add("🕶️ 天氣偏熱，建議穿著透氣短袖、注意防曬並多補充水分。");

            if (diff >= 7)
                tips.Add($"🌡️ 日夜溫差達 {diff}°C，早晚外出請務必多帶一件外套。");

            string rainAlert;
            if (period.PoP >= 70)
                rainAlert = "☔ 降雨機率極高，外出請務必攜帶雨傘並穿著防滑防水鞋具！";
            else if (period.PoP >= 30)
                rainAlert = "🌂 有局部短暫雨機會，建議隨身攜帶摺疊傘備用。";
            else
                rainAlert = "☀️ 降雨機率低，適合安排戶外活動與旅遊行程。";

            return (string.Join("\n", tips), rainAlert);
        }

        /// <summary>
        /// 內建離線範例資料（方便未申請金鑰前立即測試圖表與存檔功能）
        /// </summary>
        public List<CityWeatherViewModel> GetSampleData()
        {
            DateTime now = DateTime.Now;
            string t1s = now.ToString("yyyy-MM-dd 12:00:00");
            string t1e = now.ToString("yyyy-MM-dd 18:00:00");
            string t2s = now.ToString("yyyy-MM-dd 18:00:00");
            string t2e = now.AddDays(1).ToString("yyyy-MM-dd 06:00:00");
            string t3s = now.AddDays(1).ToString("yyyy-MM-dd 06:00:00");
            string t3e = now.AddDays(1).ToString("yyyy-MM-dd 18:00:00");

            var sampleSpecs = new (string City, string Wx, int PoP, int MinT, int MaxT, string CI)[]
            {
                ("臺北市", "陰短暫雨", 70, 16, 20, "稍有寒意"),
                ("新北市", "陰短暫雨", 70, 15, 19, "稍有寒意"),
                ("基隆市", "陰有雨", 80, 15, 18, "寒冷至稍有寒意"),
                ("桃園市", "陰時多雲短暫雨", 50, 15, 20, "稍有寒意"),
                ("新竹市", "多雲時陰", 20, 16, 21, "稍有寒意至舒適"),
                ("新竹縣", "多雲時陰", 20, 15, 21, "稍有寒意至舒適"),
                ("苗栗縣", "多雲", 10, 15, 22, "稍有寒意至舒適"),
                ("臺中市", "晴時多雲", 10, 17, 25, "舒適"),
                ("彰化縣", "晴時多雲", 10, 17, 24, "舒適"),
                ("南投縣", "晴時多雲", 10, 16, 25, "舒適"),
                ("雲林縣", "晴時多雲", 10, 17, 25, "舒適"),
                ("嘉義市", "晴時多雲", 10, 17, 26, "舒適"),
                ("嘉義縣", "晴時多雲", 10, 17, 25, "舒適"),
                ("臺南市", "晴時多雲", 10, 19, 26, "舒適"),
                ("高雄市", "晴時多雲", 10, 20, 27, "舒適"),
                ("屏東縣", "晴時多雲", 10, 19, 28, "舒適至悶熱"),
                ("宜蘭縣", "陰有雨", 80, 16, 19, "稍有寒意"),
                ("花蓮縣", "陰短暫雨", 60, 17, 21, "稍有寒意至舒適"),
                ("臺東縣", "多雲短暫雨", 30, 19, 24, "舒適"),
                ("澎湖縣", "多雲", 10, 18, 22, "舒適"),
                ("金門縣", "晴時多雲", 10, 14, 20, "稍有寒意"),
                ("連江縣", "多雲時陰", 20, 11, 15, "寒冷")
            };

            var list = new List<CityWeatherViewModel>();
            foreach (var s in sampleSpecs)
            {
                var periods = new List<ForecastPeriod>
                {
                    new ForecastPeriod { StartTime = t1s, EndTime = t1e, ShortLabel = FormatShortTimeLabel(t1s, 0), Wx = s.Wx, PoP = s.PoP, MinT = s.MinT, MaxT = s.MaxT, CI = s.CI },
                    new ForecastPeriod { StartTime = t2s, EndTime = t2e, ShortLabel = FormatShortTimeLabel(t2s, 1), Wx = s.Wx, PoP = Math.Max(0, s.PoP - 10), MinT = s.MinT - 2, MaxT = s.MaxT - 3, CI = "稍有寒意" },
                    new ForecastPeriod { StartTime = t3s, EndTime = t3e, ShortLabel = FormatShortTimeLabel(t3s, 2), Wx = "多雲時晴", PoP = Math.Max(10, s.PoP - 20), MinT = s.MinT + 1, MaxT = s.MaxT + 2, CI = "舒適" }
                };

                var vm = new CityWeatherViewModel
                {
                    CityName = s.City,
                    Periods = periods,
                    IsSelected = s.City is "臺北市" or "臺中市" or "臺南市" or "高雄市" or "宜蘭縣"
                };
                (vm.OutfitAdvice, vm.RainAlert) = GenerateSmartAdvice(periods[0]);
                list.Add(vm);
            }

            return list;
        }

        /// <summary>
        /// 將使用者勾選的部分資料匯出為 CSV 檔（含 UTF-8 BOM，Excel 開啟不亂碼）
        /// </summary>
        public void ExportToCsv(IEnumerable<CityWeatherViewModel> selectedItems, string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("縣市,預報時段,天氣現象,最低溫(°C),最高溫(°C),降雨機率(%),舒適度,智慧穿搭建議,降雨提醒");

            foreach (var item in selectedItems)
            {
                string adviceSingleLine = item.OutfitAdvice.Replace("\n", " ");
                sb.AppendLine(string.Join(",",
                    EscapeCsv(item.CityName),
                    EscapeCsv(item.CurrentTimeRange),
                    EscapeCsv(item.CurrentWx),
                    item.CurrentMinT,
                    item.CurrentMaxT,
                    item.CurrentPoP,
                    EscapeCsv(item.CurrentCI),
                    EscapeCsv(adviceSingleLine),
                    EscapeCsv(item.RainAlert)
                ));
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }

        /// <summary>
        /// 將使用者勾選的部分資料匯出為 JSON 檔
        /// </summary>
        public void ExportToJson(IEnumerable<CityWeatherViewModel> selectedItems, string filePath)
        {
            var exportData = selectedItems.Select(x => new
            {
                x.CityName,
                x.CurrentTimeRange,
                x.CurrentWx,
                x.CurrentMinT,
                x.CurrentMaxT,
                x.CurrentPoP,
                x.CurrentCI,
                x.OutfitAdvice,
                x.RainAlert,
                Forecast36Hours = x.Periods
            }).ToList();

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            string json = JsonSerializer.Serialize(exportData, options);
            File.WriteAllText(filePath, json, Encoding.UTF8);
        }

        private static string EscapeCsv(string value)
        {
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }
            return value;
        }
    }
}
