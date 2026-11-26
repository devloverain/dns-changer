using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using TurboDns.Models;
using TurboDns.Services;

namespace TurboDns;

public partial class DnsManagerWindow : Window, INotifyPropertyChanged, IComponentConnector
{
	private DnsProvider? _selectedProvider;

	private string _editName = "";

	private string _editDns1 = "";

	private string _editDns2 = "";

	private bool _editPinned;

	private bool _isAddMode = true;

	public bool IsAddMode
	{
		get => _isAddMode;
		set
		{
			if (_isAddMode != value)
			{
				_isAddMode = value;
				OnPropertyChanged("IsAddMode");
				OnPropertyChanged("AddPanelVisibility");
				OnPropertyChanged("EditPanelVisibility");
				OnPropertyChanged("ModeTitleText");
			}
		}
	}

	public Visibility AddPanelVisibility => IsAddMode ? Visibility.Visible : Visibility.Collapsed;

	public Visibility EditPanelVisibility => IsAddMode ? Visibility.Collapsed : Visibility.Visible;

	public string ModeTitleText => IsAddMode ? "NEW PROVIDER" : "EDIT PROVIDER";

	public ObservableCollection<DnsProvider> Providers { get; } = new ObservableCollection<DnsProvider>();

	public DnsProvider? SelectedProvider
	{
		get
		{
			return _selectedProvider;
		}
		set
		{
			_selectedProvider = value;
			OnPropertyChanged("SelectedProvider");
			if (_selectedProvider != null)
			{
				IsAddMode = false;
			}
			LoadEditForm();
		}
	}

	public string EditName
	{
		get
		{
			return _editName;
		}
		set
		{
			_editName = value;
			OnPropertyChanged("EditName");
		}
	}

	public string EditDns1
	{
		get
		{
			return _editDns1;
		}
		set
		{
			_editDns1 = value;
			OnPropertyChanged("EditDns1");
		}
	}

	public string EditDns2
	{
		get
		{
			return _editDns2;
		}
		set
		{
			_editDns2 = value;
			OnPropertyChanged("EditDns2");
		}
	}

	public bool EditPinned
	{
		get
		{
			return _editPinned;
		}
		set
		{
			_editPinned = value;
			OnPropertyChanged("EditPinned");
		}
	}

	public ICommand AddCommand { get; }

	public ICommand SaveCommand { get; }

	public ICommand DeleteCommand { get; }

	public event PropertyChangedEventHandler? PropertyChanged;

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	public DnsManagerWindow()
	{
		InitializeComponent();
		DataContext = this;
		LoadProviders();
		AddCommand = new RelayCommand((object? _) =>
		{
			AddNew();
		});
		SaveCommand = new RelayCommand((object? _) =>
		{
			SaveCurrent();
		});
		DeleteCommand = new RelayCommand((object? _) =>
		{
			DeleteCurrent();
		});
	}

	private void LoadProviders()
	{
		Providers.Clear();
		foreach (DnsProvider item in DnsProviderStore.Load())
		{
			Providers.Add(item);
		}
	}

	private void LoadEditForm()
	{
		if (SelectedProvider != null)
		{
			EditName = SelectedProvider.Name;
			EditDns1 = SelectedProvider.Servers.ElementAtOrDefault(0) ?? "";
			EditDns2 = SelectedProvider.Servers.ElementAtOrDefault(1) ?? "";
			EditPinned = SelectedProvider.IsPinned;
		}
		else
		{
			ClearForm();
		}
	}

	private void ClearForm()
	{
		EditName = "";
		EditDns1 = "";
		EditDns2 = "";
		EditPinned = false;
	}

	private void AddNew()
	{
		if (!string.IsNullOrWhiteSpace(EditName))
		{
			DnsProvider dnsProvider = new DnsProvider
			{
				Name = EditName,
				Servers = new List<string>(),
				IsPinned = EditPinned
			};
			if (!string.IsNullOrWhiteSpace(EditDns1))
			{
				dnsProvider.Servers.Add(EditDns1);
			}
			if (!string.IsNullOrWhiteSpace(EditDns2))
			{
				dnsProvider.Servers.Add(EditDns2);
			}
			Providers.Add(dnsProvider);
			SelectedProvider = dnsProvider;
			SaveAll();
		}
	}

	private void SaveCurrent()
	{
		if (SelectedProvider != null)
		{
			SelectedProvider.Name = EditName;
			SelectedProvider.IsPinned = EditPinned;
			SelectedProvider.Servers.Clear();
			if (!string.IsNullOrWhiteSpace(EditDns1))
			{
				SelectedProvider.Servers.Add(EditDns1);
			}
			if (!string.IsNullOrWhiteSpace(EditDns2))
			{
				SelectedProvider.Servers.Add(EditDns2);
			}
			int index = Providers.IndexOf(SelectedProvider);
			Providers[index] = SelectedProvider;
			SelectedProvider = Providers[index];
			SaveAll();
		}
	}

	private void DeleteCurrent()
	{
		if (SelectedProvider != null && MessageBox.Show("Delete " + SelectedProvider.Name + "?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
		{
			Providers.Remove(SelectedProvider);
			SelectedProvider = null;
			SaveAll();
		}
	}

	private void SaveAll()
	{
		DnsProviderStore.Save(Providers.ToList());
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void SwitchToAddMode_Click(object sender, RoutedEventArgs e)
	{
		IsAddMode = true;
		_selectedProvider = null;
		OnPropertyChanged("SelectedProvider");
		ClearForm();
	}

	private void SwitchToEditMode_Click(object sender, RoutedEventArgs e)
	{
		IsAddMode = false;
		if (SelectedProvider == null && Providers.Count > 0)
		{
			SelectedProvider = Providers[0];
		}
		else
		{
			LoadEditForm();
		}
	}
}
