using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace TurboDns;

public class GameProfileView : INotifyPropertyChanged
{
	private string _name;

	private string _newEndpointName = "";

	private string _newEndpointAddress = "";

	private string _statusText = "";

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

	public ObservableCollection<GameEndpointView> Endpoints { get; } = new ObservableCollection<GameEndpointView>();

	public string NewEndpointName
	{
		get
		{
			return _newEndpointName;
		}
		set
		{
			_newEndpointName = value;
			OnPropertyChanged("NewEndpointName");
		}
	}

	public string NewEndpointAddress
	{
		get
		{
			return _newEndpointAddress;
		}
		set
		{
			_newEndpointAddress = value;
			OnPropertyChanged("NewEndpointAddress");
		}
	}

	public string StatusText
	{
		get
		{
			return _statusText;
		}
		set
		{
			_statusText = value;
			OnPropertyChanged("StatusText");
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	public GameProfileView(string name, List<GameEndpointData> endpoints)
	{
		_name = name;
		foreach (GameEndpointData endpoint in endpoints)
		{
			Endpoints.Add(new GameEndpointView(endpoint.Name, endpoint.Address));
		}
	}

	public GameProfileData ToData()
	{
		return new GameProfileData
		{
			Name = Name,
			Endpoints = Endpoints.Select((GameEndpointView e) => new GameEndpointData(e.Name, e.Address)).ToList()
		};
	}

	public static GameProfileView FromData(GameProfileData data)
	{
		return new GameProfileView(data.Name, data.Endpoints ?? new List<GameEndpointData>());
	}
}
