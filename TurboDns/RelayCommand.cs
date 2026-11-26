using System;
using System.Windows.Input;

namespace TurboDns;

public class RelayCommand : ICommand
{
	private readonly Action<object?> _execute;

	public event EventHandler? CanExecuteChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	public RelayCommand(Action<object?> execute)
	{
		_execute = execute;
	}

	public bool CanExecute(object? parameter)
	{
		return true;
	}

	public void Execute(object? parameter)
	{
		_execute(parameter);
	}
}
