using System.ComponentModel;
using System.Windows.Media;

namespace TurboDns;

public class DnsServerView : INotifyPropertyChanged
{
	private int? _latencyMs;

	public int Index { get; }

	public string Address { get; }

	public int? LatencyMs
	{
		get
		{
			return _latencyMs;
		}
		private set
		{
			_latencyMs = value;
			OnPropertyChanged("LatencyMs");
			OnPropertyChanged("LatencyText");
			OnPropertyChanged("LatencyPillText");
			OnPropertyChanged("LatencyStatusText");
			OnPropertyChanged("LatencyBrush");
			OnPropertyChanged("LatencyPillBg");
		}
	}

	public string LatencyText
	{
		get
		{
			int? latencyMs = LatencyMs;
			if (latencyMs.HasValue)
			{
				int valueOrDefault = latencyMs.GetValueOrDefault();
				return $"{valueOrDefault}";
			}
			return "999+";
		}
	}

	public string LatencyPillText => LatencyMs.HasValue ? $"{LatencyMs.Value} ms" : "999+ ms";

	public string LatencyStatusText
	{
		get
		{
			if (!LatencyMs.HasValue) return "Timeout";
			if (LatencyMs <= 110) return "Excellent";
			if (LatencyMs <= 450) return "Moderate";
			return "High";
		}
	}

	public Brush LatencyBrush
	{
		get
		{
			int? latencyMs = LatencyMs;
			if (!latencyMs.HasValue)
			{
				return new SolidColorBrush(Color.FromRgb(248, 113, 113));
			}
			if (latencyMs <= 110)
			{
				return new SolidColorBrush(Color.FromRgb(52, 211, 153));
			}
			if (latencyMs <= 450)
			{
				return new SolidColorBrush(Color.FromRgb(251, 191, 36));
			}
			return new SolidColorBrush(Color.FromRgb(248, 113, 113));
		}
	}

	public Brush LatencyPillBg
	{
		get
		{
			int? latencyMs = LatencyMs;
			if (!latencyMs.HasValue)
			{
				return new SolidColorBrush(Color.FromArgb(36, 248, 113, 113));
			}
			if (latencyMs <= 110)
			{
				return new SolidColorBrush(Color.FromArgb(36, 52, 211, 153));
			}
			if (latencyMs <= 450)
			{
				return new SolidColorBrush(Color.FromArgb(36, 251, 191, 36));
			}
			return new SolidColorBrush(Color.FromArgb(36, 248, 113, 113));
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	public DnsServerView(int index, string address)
	{
		Index = index;
		Address = address;
	}

	public void SetLatency(int? latencyMs)
	{
		LatencyMs = latencyMs;
	}
}
