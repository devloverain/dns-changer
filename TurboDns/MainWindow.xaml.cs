using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using TurboDns.Models;
using TurboDns.Services;

namespace TurboDns;

public partial class MainWindow : Window, INotifyPropertyChanged, IComponentConnector, IStyleConnector
{
	private DnsProviderView? _selectedProvider;

	private string? _selectedChartServer;

	private string _selectedChartRange = "24h";

	private GameProfileView? _selectedGame;

	private string _newGameName = "";

	private List<string> _currentDnsServers = new List<string>();

	private string _currentProviderName = string.Empty;

	private string _adminStatus = string.Empty;

	private string _providerFilterText = "";

	private ListCollectionView? _providersView;

	private readonly DispatcherTimer _countdownTimer = new DispatcherTimer();

	private readonly DispatcherTimer _historySaveTimer = new DispatcherTimer();

	private readonly DispatcherTimer _chartRenderTimer = new DispatcherTimer();

	private readonly DispatcherTimer _gamePingTimer = new DispatcherTimer();

	private readonly DispatcherTimer _gameProfilesSaveTimer = new DispatcherTimer();

	private int _pingCountdownSeconds = 5;

	private string _pingCountdownText = "Next ping in: 5s";

	private bool _pingInProgress;

	private readonly SemaphoreSlim _pingConcurrency = new SemaphoreSlim(10, 10);

	private readonly Dictionary<string, List<PingSample>> _history = new Dictionary<string, List<PingSample>>(StringComparer.OrdinalIgnoreCase);

	private bool _historyDirty;

	private List<ChartPoint> _chartPoints = new List<ChartPoint>();

	private DateTime _chartStartUtc;

	private DateTime _chartEndUtc;

	private CancellationTokenSource? _gamePingCts;

	private readonly SemaphoreSlim _gamePingConcurrency = new SemaphoreSlim(6, 6);

	private bool _gameProfilesDirty;

	public ObservableCollection<DnsProviderView> Providers { get; } = new ObservableCollection<DnsProviderView>();

	public ObservableCollection<ToastMessage> Toasts { get; } = new ObservableCollection<ToastMessage>();

	public ObservableCollection<string> DisplayedCurrentDnsServers { get; } = new ObservableCollection<string>();

	public ObservableCollection<string> ChartServers { get; } = new ObservableCollection<string>();

	public ObservableCollection<string> ChartRanges { get; } = new ObservableCollection<string> { "1h", "24h", "7d", "30d" };

	public ObservableCollection<GameProfileView> Games { get; } = new ObservableCollection<GameProfileView>();

	public DnsProviderView? SelectedProvider
	{
		get
		{
			return _selectedProvider;
		}
		set
		{
			_selectedProvider = value;
			OnPropertyChanged("SelectedProvider");
		}
	}

	public string? SelectedChartServer
	{
		get
		{
			return _selectedChartServer;
		}
		set
		{
			_selectedChartServer = value;
			OnPropertyChanged("SelectedChartServer");
			ScheduleChartRender();
		}
	}

	public string SelectedChartRange
	{
		get
		{
			return _selectedChartRange;
		}
		set
		{
			_selectedChartRange = value;
			OnPropertyChanged("SelectedChartRange");
			ScheduleChartRender();
		}
	}

	public GameProfileView? SelectedGame
	{
		get
		{
			return _selectedGame;
		}
		set
		{
			_selectedGame = value;
			OnPropertyChanged("SelectedGame");
		}
	}

	public string NewGameName
	{
		get
		{
			return _newGameName;
		}
		set
		{
			_newGameName = value;
			OnPropertyChanged("NewGameName");
		}
	}

	public string CurrentProviderName
	{
		get
		{
			return _currentProviderName;
		}
		set
		{
			_currentProviderName = value;
			OnPropertyChanged("CurrentProviderName");
		}
	}

	public string AdminStatus
	{
		get
		{
			return _adminStatus;
		}
		set
		{
			_adminStatus = value;
			OnPropertyChanged("AdminStatus");
		}
	}

	public string ProviderFilterText
	{
		get
		{
			return _providerFilterText;
		}
		set
		{
			_providerFilterText = value;
			OnPropertyChanged("ProviderFilterText");
			_providersView?.Refresh();
		}
	}

	public string PingCountdownText
	{
		get
		{
			return _pingCountdownText;
		}
		set
		{
			_pingCountdownText = value;
			OnPropertyChanged("PingCountdownText");
		}
	}

	private string AppDataDir => DnsProviderStore.GetDirectory();

	private string LegacyDir => AppDomain.CurrentDomain.BaseDirectory;

	private string GameProfilesPath => System.IO.Path.Combine(AppDataDir, "game-servers.json");

	private string LegacyGameProfilesPath => System.IO.Path.Combine(LegacyDir, "game-servers.json");

	private string PingHistoryPath => System.IO.Path.Combine(AppDataDir, "ping-history.json");

	private string LegacyPingHistoryPath => System.IO.Path.Combine(LegacyDir, "ping-history.json");

	public event PropertyChangedEventHandler? PropertyChanged;

	private readonly DispatcherTimer _sparklineTimer = new DispatcherTimer();

	private double _sparklinePhase;

	private double _pingProgressValue = 5.0;

	private int _latestActiveLatency = 24;

	public string AdminShortBadge => DnsService.IsAdministrator() ? "Admin Active" : "Standard Mode";

	public string CurrentDnsDisplay
	{
		get
		{
			string ips = string.Join(" / ", _currentDnsServers.Take(2));
			return string.IsNullOrWhiteSpace(ips) ? CurrentProviderName : $"{CurrentProviderName}  •  {ips}";
		}
	}

	public string LiveLatencyText => $"{_latestActiveLatency} ms";

	public string LiveTelemetryText => $"Active: {CurrentProviderName}    •    Providers: {Providers.Count}    •    Status: Healthy";

	public double PingProgressValue
	{
		get => _pingProgressValue;
		set
		{
			_pingProgressValue = value;
			OnPropertyChanged("PingProgressValue");
		}
	}

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	public MainWindow()
	{
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Expected Obj, but got Unknown
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Expected Obj, but got Unknown
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Expected Obj, but got Unknown
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Expected Obj, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Expected Obj, but got Unknown
		InitializeComponent();
		DataContext = this;
		LoadProviders();
		LoadGames();
		LoadPingHistory();
		SetupProvidersView();
		RefreshChartServers();
		RefreshCurrentDns();
		SetupHistorySaveTimer();
		SetupChartRenderTimer();
		SetupGameProfilesSaveTimer();
		SetupGamePingTimer();
		StartLivePing();
		StartLiveSparkline();
	}

	private void LoadProviders()
	{
		Providers.Clear();
		foreach (DnsProvider item in DnsProviderStore.Load())
		{
			Providers.Add(DnsProviderView.FromModel(item));
		}
		SelectedProvider = Providers.FirstOrDefault();
	}

	private void SetupProvidersView()
	{
		_providersView = (ListCollectionView)CollectionViewSource.GetDefaultView(Providers);
		_providersView.SortDescriptions.Clear();
		_providersView.SortDescriptions.Add(new SortDescription("IsPinned", ListSortDirection.Descending));
		_providersView.SortDescriptions.Add(new SortDescription("Name", ListSortDirection.Ascending));
		if (_providersView.CanChangeLiveFiltering)
		{
			_providersView.IsLiveFiltering = true;
		}
		if (_providersView.CanChangeLiveSorting)
		{
			_providersView.IsLiveSorting = true;
			_providersView.LiveSortingProperties.Add("IsPinned");
			_providersView.LiveSortingProperties.Add("Name");
		}
		_providersView.Filter = ProviderFilter;
		_providersView.Refresh();
	}

	private void RefreshCurrentDns()
	{
		_currentDnsServers = DnsService.GetCurrentDnsServers();
		CurrentProviderName = (DnsService.HasAnyStaticDnsConfigured() ? ResolveCurrentProviderName(_currentDnsServers) : "Automatic (DHCP)");
		AdminStatus = (DnsService.IsAdministrator() ? "Running as Administrator" : "Run as Administrator to apply DNS");
		DisplayedCurrentDnsServers.Clear();
		foreach (string item in _currentDnsServers.Take(2))
		{
			DisplayedCurrentDnsServers.Add(item);
		}
		RefreshChartServers();
		string text = _currentDnsServers.FirstOrDefault();
		if (!string.IsNullOrWhiteSpace(text))
		{
			SelectedChartServer = text;
		}
		OnPropertyChanged("AdminShortBadge");
		OnPropertyChanged("CurrentDnsDisplay");
		OnPropertyChanged("LiveTelemetryText");
	}

	private string ResolveCurrentProviderName(List<string> servers)
	{
		foreach (DnsProviderView provider in Providers)
		{
			if (SequenceEqualIgnoreOrder(servers, provider.Model.Servers))
			{
				return provider.Name;
			}
		}
		if (servers.Count != 0)
		{
			return "Custom/Unknown";
		}
		return "Automatic";
	}

	private bool SequenceEqualIgnoreOrder(IEnumerable<string> a, IEnumerable<string> b)
	{
		string[] array = a.OrderBy((string x) => x).ToArray();
		string[] array2 = b.OrderBy((string x) => x).ToArray();
		if (array.Length != array2.Length)
		{
			return false;
		}
		for (int num = 0; num < array.Length; num++)
		{
			if (!string.Equals(array[num], array2[num], StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
		return true;
	}

	private void Refresh_Click(object sender, RoutedEventArgs e)
	{
		RefreshCurrentDns();
	}

	private void Apply_Click(object sender, RoutedEventArgs e)
	{
		if (SelectedProvider == null)
		{
			return;
		}
		if (!DnsService.IsAdministrator())
		{
			ShowToast("Run as Administrator to apply DNS", "Error");
			return;
		}
		bool flag = DnsService.SetDnsServers(SelectedProvider.Model.Servers);
		RefreshCurrentDns();
		string primary = SelectedProvider.Model.Servers.FirstOrDefault();
		bool flag2 = flag || (!string.IsNullOrWhiteSpace(primary) && _currentDnsServers.Any((string s) => string.Equals(s, primary, StringComparison.OrdinalIgnoreCase)));
		ShowToast(flag2 ? "DNS applied" : "Apply may have failed", flag2 ? "Success" : "Error");
	}

	private void FlushDns_Click(object sender, RoutedEventArgs e)
	{
		bool flag = DnsService.FlushDnsCache();
		ShowToast(flag ? "DNS cache flushed" : "Flush DNS failed", flag ? "Success" : "Error");
	}

	private void ResetToDhcp_Click(object sender, RoutedEventArgs e)
	{
		if (!DnsService.IsAdministrator())
		{
			ShowToast("Run as Administrator to reset DNS", "Error");
			return;
		}
		bool flag = DnsService.ResetDnsToDhcp();
		RefreshCurrentDns();
		ShowToast(flag ? "DNS reset to DHCP and cache flushed" : "Reset to DHCP may have failed", flag ? "Success" : "Error");
	}

	private void EditProviders_Click(object sender, RoutedEventArgs e)
	{
		DnsManagerWindow dnsManagerWindow = new DnsManagerWindow();
		dnsManagerWindow.Owner = this;
		dnsManagerWindow.ShowDialog();
		LoadProviders();
		SetupProvidersView();
		RefreshCurrentDns();
	}

	private void TogglePin_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { Tag: DnsProviderView tag })
		{
			tag.IsPinned = !tag.IsPinned;
			SaveProviders();
		}
	}

	private void SaveProviders()
	{
		DnsProviderStore.Save(Providers.Select((DnsProviderView p) => p.Model).ToList());
	}

	private bool ProviderFilter(object obj)
	{
		if (!(obj is DnsProviderView dnsProviderView))
		{
			return true;
		}
		string q = ProviderFilterText?.Trim();
		if (string.IsNullOrWhiteSpace(q))
		{
			return true;
		}
		if (!dnsProviderView.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
		{
			return dnsProviderView.Servers.Any((DnsServerView s) => s.Address.Contains(q, StringComparison.OrdinalIgnoreCase));
		}
		return true;
	}

	private void StartLivePing()
	{
		_pingCountdownSeconds = 5;
		PingProgressValue = 5.0;
		PingCountdownText = $"Live ping • Next cycle in {_pingCountdownSeconds}s";
		_countdownTimer.Interval = TimeSpan.FromSeconds(1L);
		_countdownTimer.Tick += async (object? _, EventArgs _) =>
		{
			if (_pingInProgress)
			{
				PingCountdownText = "Pinging...";
			}
			else
			{
				_pingCountdownSeconds--;
				if (_pingCountdownSeconds <= 0)
				{
					PingCountdownText = "Pinging...";
					PingProgressValue = 0.0;
					await UpdatePingsAsync();
					_pingCountdownSeconds = 5;
				}
				PingProgressValue = 5.0 - _pingCountdownSeconds;
				PingCountdownText = $"Live ping • Next cycle in {_pingCountdownSeconds}s";
				UpdateLatestActiveLatency();
			}
		};
		_countdownTimer.Start();
		UpdatePingsAsync();
	}

	private void UpdateLatestActiveLatency()
	{
		string activeIp = _currentDnsServers.FirstOrDefault();
		int? ms = null;
		if (!string.IsNullOrWhiteSpace(activeIp))
		{
			ms = Providers.SelectMany((DnsProviderView p) => p.Servers)
				.FirstOrDefault((DnsServerView s) => string.Equals(s.Address, activeIp, StringComparison.OrdinalIgnoreCase))?.LatencyMs;
		}
		if (!ms.HasValue)
		{
			ms = SelectedProvider?.PrimaryServer?.LatencyMs;
		}
		if (ms.HasValue && ms.Value > 0 && ms.Value < 999)
		{
			_latestActiveLatency = ms.Value;
			OnPropertyChanged("LiveLatencyText");
		}
	}

	private void StartLiveSparkline()
	{
		_sparklineTimer.Interval = TimeSpan.FromMilliseconds(40.0);
		_sparklineTimer.Tick += delegate
		{
			_sparklinePhase += 0.14;
			DrawLiveSparkline();
		};
		_sparklineTimer.Start();
	}

	private void LiveSparklineCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
	{
		DrawLiveSparkline();
	}

	private void DrawLiveSparkline()
	{
		if (LiveSparklineCanvas == null || LiveSparklineLine == null)
		{
			return;
		}
		double w = LiveSparklineCanvas.ActualWidth;
		double h = LiveSparklineCanvas.ActualHeight;
		if (w < 20.0 || h < 16.0)
		{
			return;
		}
		int count = 36;
		PointCollection pts = new PointCollection(count);
		double midY = h * 0.5;
		double amp = Math.Min(14.0, h * 0.28);
		double lastX = 0.0;
		double lastY = midY;
		for (int i = 0; i < count; i++)
		{
			double x = (w - 10.0) * i / (count - 1);
			double phase = (i * 0.35) - _sparklinePhase;
			double y = midY + Math.Sin(phase) * amp * 0.72 + Math.Cos(phase * 1.7) * amp * 0.28;
			pts.Add(new Point(x, y));
			lastX = x;
			lastY = y;
		}
		LiveSparklineLine.Points = pts;
		if (LiveSparklineGlow != null && LiveSparklineDot != null)
		{
			System.Windows.Controls.Canvas.SetLeft(LiveSparklineGlow, lastX - 7.0);
			System.Windows.Controls.Canvas.SetTop(LiveSparklineGlow, lastY - 7.0);
			LiveSparklineGlow.Visibility = Visibility.Visible;
			System.Windows.Controls.Canvas.SetLeft(LiveSparklineDot, lastX - 3.5);
			System.Windows.Controls.Canvas.SetTop(LiveSparklineDot, lastY - 3.5);
			LiveSparklineDot.Visibility = Visibility.Visible;
		}
	}

	private async Task UpdatePingsAsync()
	{
		if (_pingInProgress)
		{
			return;
		}
		_pingInProgress = true;
		try
		{
			await Task.WhenAll((from s in Providers.SelectMany((DnsProviderView p) => p.Servers).ToList()
				select PingAndUpdateAsync(s)).ToList());
			ScheduleHistorySave();
			ScheduleChartRender();
		}
		finally
		{
			_pingInProgress = false;
		}
	}

	private async Task PingAndUpdateAsync(DnsServerView server)
	{
		await _pingConcurrency.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			int num = 0;
			try
			{
				using Ping ping = new Ping();
				PingReply pingReply = await ping.SendPingAsync(server.Address, 2000).ConfigureAwait(continueOnCapturedContext: false);
				int? latency = ((pingReply.Status == IPStatus.Success) ? new int?((int)pingReply.RoundtripTime) : ((int?)null));
				await ((DispatcherObject)this).Dispatcher.InvokeAsync((Action)(() =>
				{
					server.SetLatency(latency);
					AddHistorySample(server.Address, latency ?? 999);
				}));
			}
			catch
			{
				num = 1;
			}
			if (num == 1)
			{
				await ((DispatcherObject)this).Dispatcher.InvokeAsync((Action)(() =>
				{
					server.SetLatency(null);
					AddHistorySample(server.Address, 999);
				}));
			}
		}
		finally
		{
			_pingConcurrency.Release();
		}
	}

	private void RefreshChartServers()
	{
		ChartServers.Clear();
		foreach (string item in (from x in (from x in Providers.SelectMany((DnsProviderView p) => p.Servers)
				select x.Address).Concat(_currentDnsServers)
			where !string.IsNullOrWhiteSpace(x)
			select x).Distinct(StringComparer.OrdinalIgnoreCase))
		{
			ChartServers.Add(item);
		}
		if (SelectedChartServer == null || !ChartServers.Contains(SelectedChartServer))
		{
			SelectedChartServer = ChartServers.FirstOrDefault();
		}
	}

	private void LoadGames()
	{
		Games.Clear();
		foreach (GameProfileData item in LoadGameProfilesFromDisk())
		{
			Games.Add(GameProfileView.FromData(item));
		}
		NormalizeLoadedGameProfiles();
		if (Games.Count == 0)
		{
			Games.Add(new GameProfileView("Dota 2", new List<GameEndpointData>
			{
				new GameEndpointData("Dubai", "185.25.183.179"),
				new GameEndpointData("EU West", "155.133.252.84"),
				new GameEndpointData("EU East", "162.254.196.66")
			}));
			Games.Add(new GameProfileView("WoW", new List<GameEndpointData>
			{
				new GameEndpointData("EU", "eu.battle.net")
			}));
			SaveGameProfilesToDisk();
		}
		foreach (GameProfileView game in Games)
		{
			AttachGameHandlers(game);
		}
		SelectedGame = Games.FirstOrDefault();
	}

	private void NormalizeLoadedGameProfiles()
	{
		GameProfileView gameProfileView = Games.FirstOrDefault((GameProfileView g) => string.Equals(g.Name, "wow", StringComparison.OrdinalIgnoreCase));
		if (gameProfileView != null)
		{
			gameProfileView.Name = "WoW";
		}
		List<GameProfileView> list = Games.Where((GameProfileView g) => string.Equals(g.Name, "wow", StringComparison.OrdinalIgnoreCase) || string.Equals(g.Name, "WoW", StringComparison.OrdinalIgnoreCase)).ToList();
		if (list.Count > 1)
		{
			GameProfileView gameProfileView2 = list[0];
			foreach (GameProfileView item in list.Skip(1))
			{
				foreach (GameEndpointView ep in item.Endpoints)
				{
					if (!gameProfileView2.Endpoints.Any((GameEndpointView x) => string.Equals(x.Name, ep.Name, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Address, ep.Address, StringComparison.OrdinalIgnoreCase)))
					{
						gameProfileView2.Endpoints.Add(ep);
					}
				}
				Games.Remove(item);
			}
		}
		GameProfileView gameProfileView3 = Games.FirstOrDefault((GameProfileView g) => string.Equals(g.Name, "Dota 2", StringComparison.OrdinalIgnoreCase));
		if (gameProfileView3 != null)
		{
			foreach (GameEndpointView item2 in gameProfileView3.Endpoints.Where((GameEndpointView e) => string.Equals(e.Name, "Wow", StringComparison.OrdinalIgnoreCase)).ToList())
			{
				gameProfileView3.Endpoints.Remove(item2);
			}
			EnsureEndpoint(gameProfileView3, "Dubai", "185.25.183.179");
			EnsureEndpoint(gameProfileView3, "EU West", "155.133.252.84");
			EnsureEndpoint(gameProfileView3, "EU East", "162.254.196.66");
		}
		GameProfileView gameProfileView4 = Games.FirstOrDefault((GameProfileView g) => string.Equals(g.Name, "WoW", StringComparison.OrdinalIgnoreCase));
		if (gameProfileView4 == null)
		{
			gameProfileView4 = new GameProfileView("WoW", new List<GameEndpointData>());
			Games.Add(gameProfileView4);
		}
		if (gameProfileView4.Endpoints.Count == 0)
		{
			EnsureEndpoint(gameProfileView4, "EU", "eu.battle.net");
		}
	}

	private void EnsureEndpoint(GameProfileView game, string name, string address)
	{
		if (!game.Endpoints.Any((GameEndpointView e) => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase) && string.Equals(e.Address, address, StringComparison.OrdinalIgnoreCase)))
		{
			game.Endpoints.Add(new GameEndpointView(name, address));
		}
	}

	private void AttachGameHandlers(GameProfileView game)
	{
		game.PropertyChanged += (object? _, PropertyChangedEventArgs args) =>
		{
			if (string.Equals(args.PropertyName, "Name", StringComparison.Ordinal))
			{
				ScheduleGameProfilesSave();
			}
		};
		foreach (GameEndpointView endpoint2 in game.Endpoints)
		{
			AttachEndpointHandlers(endpoint2);
		}
		game.Endpoints.CollectionChanged += (object? _, NotifyCollectionChangedEventArgs args) =>
		{
			if (args.NewItems != null)
			{
				foreach (object newItem in args.NewItems)
				{
					if (newItem is GameEndpointView endpoint)
					{
						AttachEndpointHandlers(endpoint);
					}
				}
			}
			ScheduleGameProfilesSave();
		};
	}

	private void AttachEndpointHandlers(GameEndpointView endpoint)
	{
		endpoint.PropertyChanged += (object? _, PropertyChangedEventArgs args) =>
		{
			if (string.Equals(args.PropertyName, "Name", StringComparison.Ordinal) || string.Equals(args.PropertyName, "Address", StringComparison.Ordinal))
			{
				ScheduleGameProfilesSave();
			}
		};
	}

	private void SetupGameProfilesSaveTimer()
	{
		_gameProfilesSaveTimer.Interval = TimeSpan.FromMilliseconds(450L, 0L);
		_gameProfilesSaveTimer.Tick += (object? _, EventArgs _) =>
		{
			_gameProfilesSaveTimer.Stop();
			SaveGameProfilesNow();
		};
	}

	private void ScheduleGameProfilesSave()
	{
		_gameProfilesDirty = true;
		_gameProfilesSaveTimer.Stop();
		_gameProfilesSaveTimer.Start();
	}

	private void SaveGameProfilesNow()
	{
		if (_gameProfilesDirty)
		{
			SaveGameProfilesToDisk();
			_gameProfilesDirty = false;
		}
	}

	private void SetupGamePingTimer()
	{
		_gamePingTimer.Interval = TimeSpan.FromSeconds(1L);
		_gamePingTimer.Tick += async (object? _, EventArgs _) =>
		{
			if (_gamePingCts == null || SelectedGame == null)
			{
				return;
			}
			try
			{
				await PingGameEndpointsOnceAsync(SelectedGame, _gamePingCts.Token);
			}
			catch
			{
			}
		};
	}

	private async Task PingGameEndpointsOnceAsync(GameProfileView game, CancellationToken ct)
	{
		await Task.WhenAll((from e in game.Endpoints.ToList()
			select PingGameEndpointAsync(e, ct)).ToList());
	}

	private async Task PingGameEndpointAsync(GameEndpointView endpoint, CancellationToken ct)
	{
		await _gamePingConcurrency.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			int num = 0;
			try
			{
				using Ping ping = new Ping();
				PingReply reply = await ping.SendPingAsync(endpoint.Address, 2000).ConfigureAwait(continueOnCapturedContext: false);
				await ((DispatcherObject)this).Dispatcher.InvokeAsync((Action)(() =>
				{
					endpoint.Sent++;
					if (reply.Status == IPStatus.Success)
					{
						endpoint.LatencyMs = (int)reply.RoundtripTime;
					}
					else
					{
						endpoint.LostIn++;
						endpoint.LatencyMs = null;
					}
				}));
			}
			catch
			{
				num = 1;
			}
			if (num == 1)
			{
				await ((DispatcherObject)this).Dispatcher.InvokeAsync((Action)(() =>
				{
					endpoint.Sent++;
					endpoint.LostOut++;
					endpoint.LatencyMs = null;
				}));
			}
		}
		finally
		{
			_gamePingConcurrency.Release();
		}
	}

	private void StartGamePing_Click(object sender, RoutedEventArgs e)
	{
		if (SelectedGame == null || _gamePingCts != null)
		{
			return;
		}
		_gamePingCts = new CancellationTokenSource();
		foreach (GameProfileView game in Games)
		{
			game.StatusText = "";
		}
		SelectedGame.StatusText = "Running...";
		_gamePingTimer.Start();
	}

	private void StopGamePing_Click(object sender, RoutedEventArgs e)
	{
		_gamePingTimer.Stop();
		_gamePingCts?.Cancel();
		_gamePingCts?.Dispose();
		_gamePingCts = null;
		if (SelectedGame != null)
		{
			SelectedGame.StatusText = "Stopped";
		}
	}

	private void ResetGameStats_Click(object sender, RoutedEventArgs e)
	{
		if (SelectedGame == null)
		{
			return;
		}
		foreach (GameEndpointView endpoint in SelectedGame.Endpoints)
		{
			endpoint.ResetStats();
		}
		SelectedGame.StatusText = ((_gamePingCts == null) ? "" : "Running...");
	}

	private void AddGameEndpointForGame_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { Tag: GameProfileView tag })
		{
			string text = tag.NewEndpointName.Trim();
			string text2 = tag.NewEndpointAddress.Trim();
			if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(text2))
			{
				tag.Endpoints.Add(new GameEndpointView(text, text2));
				tag.NewEndpointName = "";
				tag.NewEndpointAddress = "";
				ScheduleGameProfilesSave();
			}
		}
	}

	private void AddGame_Click(object sender, RoutedEventArgs e)
	{
		string name = NewGameName.Trim();
		if (!string.IsNullOrWhiteSpace(name))
		{
			GameProfileView gameProfileView = Games.FirstOrDefault((GameProfileView g) => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
			if (gameProfileView != null)
			{
				SelectedGame = gameProfileView;
				NewGameName = "";
				return;
			}
			GameProfileView gameProfileView2 = new GameProfileView(name, new List<GameEndpointData>());
			Games.Add(gameProfileView2);
			SelectedGame = gameProfileView2;
			NewGameName = "";
			AttachGameHandlers(gameProfileView2);
			ScheduleGameProfilesSave();
		}
	}

	private List<GameProfileData> LoadGameProfilesFromDisk()
	{
		try
		{
			if (!File.Exists(GameProfilesPath) && File.Exists(LegacyGameProfilesPath))
			{
				Directory.CreateDirectory(AppDataDir);
				File.Copy(LegacyGameProfilesPath, GameProfilesPath, overwrite: true);
			}
			if (!File.Exists(GameProfilesPath))
			{
				return new List<GameProfileData>();
			}
			return JsonSerializer.Deserialize<List<GameProfileData>>(File.ReadAllText(GameProfilesPath), new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			}) ?? new List<GameProfileData>();
		}
		catch
		{
			return new List<GameProfileData>();
		}
	}

	private void SaveGameProfilesToDisk()
	{
		try
		{
			Directory.CreateDirectory(AppDataDir);
			string contents = JsonSerializer.Serialize(Games.Select((GameProfileView g) => g.ToData()).ToList(), new JsonSerializerOptions
			{
				WriteIndented = true
			});
			File.WriteAllText(GameProfilesPath, contents);
		}
		catch
		{
		}
	}

	private void LoadPingHistory()
	{
		_history.Clear();
		try
		{
			if (!File.Exists(PingHistoryPath) && File.Exists(LegacyPingHistoryPath))
			{
				Directory.CreateDirectory(AppDataDir);
				File.Copy(LegacyPingHistoryPath, PingHistoryPath, overwrite: true);
			}
			if (!File.Exists(PingHistoryPath))
			{
				return;
			}
			PingHistoryFile pingHistoryFile = JsonSerializer.Deserialize<PingHistoryFile>(File.ReadAllText(PingHistoryPath), new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			});
			if (pingHistoryFile?.Servers == null)
			{
				return;
			}
			foreach (KeyValuePair<string, List<PingSample>> server in pingHistoryFile.Servers)
			{
				_history[server.Key] = server.Value ?? new List<PingSample>();
			}
			PruneHistory();
		}
		catch
		{
		}
	}

	private void PruneHistory()
	{
		DateTime cutoff = DateTime.UtcNow.AddDays(-30.0);
		foreach (string item in _history.Keys.ToList())
		{
			List<PingSample> list = _history[item];
			list.RemoveAll((PingSample s) => s.TimeUtc < cutoff);
			if (list.Count == 0)
			{
				_history.Remove(item);
			}
		}
	}

	private void AddHistorySample(string server, int latencyMs)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime dateTime = new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, utcNow.Hour, utcNow.Minute, 0, DateTimeKind.Utc);
		if (!_history.TryGetValue(server, out List<PingSample> value))
		{
			value = new List<PingSample>();
			_history[server] = value;
		}
		if (value.Count > 0)
		{
			List<PingSample> list = value;
			if (list[list.Count - 1].TimeUtc == dateTime)
			{
				List<PingSample> list2 = value;
				list2[list2.Count - 1] = new PingSample(dateTime, latencyMs);
				goto IL_009d;
			}
		}
		value.Add(new PingSample(dateTime, latencyMs));
		goto IL_009d;
		IL_009d:
		_historyDirty = true;
	}

	private void SetupHistorySaveTimer()
	{
		_historySaveTimer.Interval = TimeSpan.FromSeconds(2L);
		_historySaveTimer.Tick += (object? _, EventArgs _) =>
		{
			_historySaveTimer.Stop();
			SavePingHistoryNow();
		};
	}

	private void ScheduleHistorySave()
	{
		if (_historyDirty)
		{
			_historySaveTimer.Stop();
			_historySaveTimer.Start();
		}
	}

	private void SavePingHistoryNow()
	{
		if (!_historyDirty)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(AppDataDir);
			PruneHistory();
			string contents = JsonSerializer.Serialize(new PingHistoryFile
			{
				Servers = _history.ToDictionary((KeyValuePair<string, List<PingSample>> k) => k.Key, (KeyValuePair<string, List<PingSample>> v) => v.Value)
			}, new JsonSerializerOptions
			{
				WriteIndented = false
			});
			File.WriteAllText(PingHistoryPath, contents);
			_historyDirty = false;
		}
		catch
		{
		}
	}

	private void SaveHistoryNow_Click(object sender, RoutedEventArgs e)
	{
		SavePingHistoryNow();
		ShowToast("History saved", "Success");
	}

	private void SetupChartRenderTimer()
	{
		_chartRenderTimer.Interval = TimeSpan.FromMilliseconds(120L, 0L);
		_chartRenderTimer.Tick += (object? _, EventArgs _) =>
		{
			_chartRenderTimer.Stop();
			RenderChart();
		};
	}

	private void ScheduleChartRender()
	{
		_chartRenderTimer.Stop();
		_chartRenderTimer.Start();
	}

	private TimeSpan GetChartRange()
	{
		return SelectedChartRange switch
		{
			"1h" => TimeSpan.FromHours(1), 
			"24h" => TimeSpan.FromHours(24), 
			"7d" => TimeSpan.FromDays(7), 
			"30d" => TimeSpan.FromDays(30), 
			_ => TimeSpan.FromHours(24), 
		};
	}

	private void RenderChart()
	{
	}

	private void ShowToast(string text, string kind = "Info")
	{
		ToastMessage toastMessage = new ToastMessage
		{
			Text = text,
			Kind = kind
		};
		Toasts.Add(toastMessage);
		RemoveToastAfterDelay(toastMessage);
	}

	private async Task RemoveToastAfterDelay(ToastMessage toast)
	{
		await Task.Delay(3000);
		Toasts.Remove(toast);
	}

	private void BtnMinimize_Click(object sender, RoutedEventArgs e)
	{
		WindowState = WindowState.Minimized;
	}

	private void BtnClose_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		base.OnClosing(e);
		SavePingHistoryNow();
		SaveGameProfilesNow();
	}
}
