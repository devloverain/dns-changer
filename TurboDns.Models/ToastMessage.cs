using System.ComponentModel;

namespace TurboDns.Models;

public class ToastMessage : INotifyPropertyChanged
{
	private string _text = string.Empty;

	private string _kind = "Info";

	public string Text
	{
		get
		{
			return _text;
		}
		set
		{
			_text = value;
			OnPropertyChanged("Text");
		}
	}

	public string Kind
	{
		get
		{
			return _kind;
		}
		set
		{
			_kind = value;
			OnPropertyChanged("Kind");
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	private void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
