using System;
using System.ComponentModel;
using System.Windows.Media;

namespace TurboDns;

public class GameEndpointView : INotifyPropertyChanged
{
	private string _name;

	private string _address;

	private int? _latencyMs;

	private int _sent;

	private int _lostOut;

	private int _lostIn;

	public string Name
	{
		get
		{
			return _name;
		}
		set
		{
			if (!string.Equals(_name, value, StringComparison.Ordinal))
			{
				_name = value;
				OnPropertyChanged("Name");
			}
		}
	}

	public string Address
	{
		get
		{
			return _address;
		}
		set
		{
			if (!string.Equals(_address, value, StringComparison.Ordinal))
			{
				_address = value;
				ResetStats();
				OnPropertyChanged("Address");
			}
		}
	}

	public int? LatencyMs
	{
		get
		{
			return _latencyMs;
		}
		set
		{
			_latencyMs = value;
			OnPropertyChanged("LatencyMs");
			OnPropertyChanged("LatencyText");
			OnPropertyChanged("LatencyBrush");
		}
	}

	public int Sent
	{
		get
		{
			return _sent;
		}
		set
		{
			_sent = value;
			OnPropertyChanged("Sent");
			OnPropertyChanged("Received");
			OnPropertyChanged("Lost");
			OnPropertyChanged("PacketLossText");
			OnPropertyChanged("PacketLossBrush");
		}
	}

	public int LostOut
	{
		get
		{
			return _lostOut;
		}
		set
		{
			_lostOut = value;
			OnPropertyChanged("LostOut");
			OnPropertyChanged("Lost");
			OnPropertyChanged("Received");
			OnPropertyChanged("PacketLossText");
			OnPropertyChanged("PacketLossBrush");
		}
	}

	public int LostIn
	{
		get
		{
			return _lostIn;
		}
		set
		{
			_lostIn = value;
			OnPropertyChanged("LostIn");
			OnPropertyChanged("Lost");
			OnPropertyChanged("Received");
			OnPropertyChanged("PacketLossText");
			OnPropertyChanged("PacketLossBrush");
		}
	}

	public int Lost => LostOut + LostIn;

	public int Received => Math.Max(0, Sent - Lost);

	public string LatencyText
	{
		get
		{
			int? latencyMs = LatencyMs;
			if (latencyMs.HasValue)
			{
				int valueOrDefault = latencyMs.GetValueOrDefault();
				return $"{valueOrDefault} ms";
			}
			return "999+";
		}
	}

	public Brush LatencyBrush
	{
		get
		{
			int? latencyMs = LatencyMs;
			if (!latencyMs.HasValue)
			{
				return new SolidColorBrush(Color.FromRgb(239, 83, 80));
			}
			if (latencyMs <= 110)
			{
				return new SolidColorBrush(Color.FromRgb(0, 200, 83));
			}
			if (latencyMs <= 450)
			{
				return new SolidColorBrush(Color.FromRgb(byte.MaxValue, 193, 7));
			}
			return new SolidColorBrush(Color.FromRgb(239, 83, 80));
		}
	}

	public double PacketLossPercent
	{
		get
		{
			if (Sent != 0)
			{
				return (double)Lost * 100.0 / (double)Sent;
			}
			return 0.0;
		}
	}

	public string PacketLossText => $"{PacketLossPercent:0.#}%";

	public Brush PacketLossBrush
	{
		get
		{
			double packetLossPercent = PacketLossPercent;
			if (packetLossPercent <= 1.0)
			{
				return new SolidColorBrush(Color.FromRgb(0, 200, 83));
			}
			if (packetLossPercent <= 5.0)
			{
				return new SolidColorBrush(Color.FromRgb(byte.MaxValue, 193, 7));
			}
			return new SolidColorBrush(Color.FromRgb(239, 83, 80));
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	public GameEndpointView(string name, string address)
	{
		_name = name;
		_address = address;
	}

	public void ResetStats()
	{
		Sent = 0;
		LostOut = 0;
		LostIn = 0;
		LatencyMs = null;
	}
}
