using System.ComponentModel;

namespace TurboDns.Models;

public class PingResultItem : INotifyPropertyChanged
{
	private string _provider = string.Empty;

	private string _server = string.Empty;

	private string _status = string.Empty;

	private string _latencyMs = string.Empty;

	public string Provider
	{
		get
		{
			return _provider;
		}
		set
		{
			_provider = value;
			OnPropertyChanged("Provider");
		}
	}

	public string Server
	{
		get
		{
			return _server;
		}
		set
		{
			_server = value;
			OnPropertyChanged("Server");
		}
	}

	public string Status
	{
		get
		{
			return _status;
		}
		set
		{
			_status = value;
			OnPropertyChanged("Status");
		}
	}

	public string LatencyMs
	{
		get
		{
			return _latencyMs;
		}
		set
		{
			_latencyMs = value;
			OnPropertyChanged("LatencyMs");
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
