using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using TurboDns.Models;

namespace TurboDns;

public class DnsProviderView : INotifyPropertyChanged
{
	public DnsProvider Model { get; }

	public ObservableCollection<DnsServerView> Servers { get; } = new ObservableCollection<DnsServerView>();

	public string Name => Model.Name;

	public string ServerSummary => string.Join("  •  ", Servers.Select((DnsServerView s) => s.Address));

	public DnsServerView? PrimaryServer => Servers.FirstOrDefault();

	public DnsServerView? SecondaryServer => Servers.Skip(1).FirstOrDefault();

	public string BestLatencyText => PrimaryServer?.LatencyPillText ?? "--";

	public Brush BestLatencyBrush => PrimaryServer?.LatencyBrush ?? new SolidColorBrush(Color.FromRgb(148, 163, 158));

	public Brush BestLatencyBg => PrimaryServer?.LatencyPillBg ?? new SolidColorBrush(Color.FromArgb(30, 148, 163, 158));

	public bool IsPinned
	{
		get
		{
			return Model.IsPinned;
		}
		set
		{
			if (Model.IsPinned != value)
			{
				Model.IsPinned = value;
				OnPropertyChanged("IsPinned");
				OnPropertyChanged("IsPinnedBadgeVisible");
				OnPropertyChanged("PinIconSource");
			}
		}
	}

	public string PinIconSource => IsPinned
		? "pack://application:,,,/pin_active.png"
		: "pack://application:,,,/pin_inactive.png";

	public Visibility IsPinnedBadgeVisible
	{
		get
		{
			if (!IsPinned)
			{
				return Visibility.Collapsed;
			}
			return Visibility.Visible;
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	private DnsProviderView(DnsProvider model)
	{
		Model = model;
		int num = 1;
		foreach (string item in model.Servers.Where((string x) => !string.IsNullOrWhiteSpace(x)).Take(2))
		{
			DnsServerView sv = new DnsServerView(num, item);
			sv.PropertyChanged += delegate
			{
				OnPropertyChanged("BestLatencyText");
				OnPropertyChanged("BestLatencyBrush");
				OnPropertyChanged("BestLatencyBg");
			};
			Servers.Add(sv);
			num++;
		}
	}

	public static DnsProviderView FromModel(DnsProvider model)
	{
		return new DnsProviderView(model);
	}
}
