using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace TaiwanWeatherWPF.Models
{
    // === 政府開放資料平台：中央氣象署 F-C0032-001 JSON 對應類別 ===

    public class CwaResponse
    {
        [JsonPropertyName("success")]
        public string Success { get; set; } = string.Empty;

        [JsonPropertyName("records")]
        public CwaRecords? Records { get; set; }
    }

    public class CwaRecords
    {
        [JsonPropertyName("datasetDescription")]
        public string DatasetDescription { get; set; } = string.Empty;

        [JsonPropertyName("location")]
        public List<CwaLocation> Location { get; set; } = new();
    }

    public class CwaLocation
    {
        [JsonPropertyName("locationName")]
        public string LocationName { get; set; } = string.Empty;

        [JsonPropertyName("weatherElement")]
        public List<CwaWeatherElement> WeatherElement { get; set; } = new();
    }

    public class CwaWeatherElement
    {
        [JsonPropertyName("elementName")]
        public string ElementName { get; set; } = string.Empty;

        [JsonPropertyName("time")]
        public List<CwaTimeSlot> Time { get; set; } = new();
    }

    public class CwaTimeSlot
    {
        [JsonPropertyName("startTime")]
        public string StartTime { get; set; } = string.Empty;

        [JsonPropertyName("endTime")]
        public string EndTime { get; set; } = string.Empty;

        [JsonPropertyName("parameter")]
        public CwaParameter? Parameter { get; set; }
    }

    public class CwaParameter
    {
        [JsonPropertyName("parameterName")]
        public string ParameterName { get; set; } = string.Empty;

        [JsonPropertyName("parameterUnit")]
        public string? ParameterUnit { get; set; }
    }

    // === 應用程式畫面與圖表使用的資料模型 ===

    public class ForecastPeriod
    {
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string ShortLabel { get; set; } = string.Empty;
        public string Wx { get; set; } = string.Empty;   // 天氣現象
        public int PoP { get; set; }                     // 降雨機率 (%)
        public int MinT { get; set; }                    // 最低溫 (°C)
        public int MaxT { get; set; }                    // 最高溫 (°C)
        public string CI { get; set; } = string.Empty;   // 舒適度
    }

    public class CityWeatherViewModel : INotifyPropertyChanged
    {
        private bool _isSelected;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public string CityName { get; set; } = string.Empty;
        public List<ForecastPeriod> Periods { get; set; } = new();

        // 近期第一時段摘要屬性（供 DataGrid 顯示與篩選）
        public string CurrentWx => Periods.Count > 0 ? Periods[0].Wx : "-";
        public int CurrentMinT => Periods.Count > 0 ? Periods[0].MinT : 0;
        public int CurrentMaxT => Periods.Count > 0 ? Periods[0].MaxT : 0;
        public string CurrentTempRange => Periods.Count > 0 ? $"{Periods[0].MinT}°C ~ {Periods[0].MaxT}°C" : "-";
        public int CurrentPoP => Periods.Count > 0 ? Periods[0].PoP : 0;
        public string CurrentPoPDisplay => $"{CurrentPoP}%";
        public string CurrentCI => Periods.Count > 0 ? Periods[0].CI : "-";
        public string CurrentTimeRange => Periods.Count > 0 ? $"{Periods[0].StartTime} ~ {Periods[0].EndTime}" : "-";

        // 創意擴充功能：智慧穿搭與外出建議
        public string OutfitAdvice { get; set; } = string.Empty;
        public string RainAlert { get; set; } = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
