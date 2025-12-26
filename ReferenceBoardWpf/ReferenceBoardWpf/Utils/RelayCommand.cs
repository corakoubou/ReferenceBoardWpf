using System;
using System.Windows.Input;

namespace ReferenceBoardWpf.Utils
{
    public sealed class RelayCommand : ICommand
    {
        private readonly Action _run;
        private readonly Func<bool>? _can;
        public event EventHandler? CanExecuteChanged;

        public RelayCommand(Action run, Func<bool>? can = null)
        {
            _run = run; _can = can;
        }

        public bool CanExecute(object? parameter) => _can?.Invoke() ?? true;
        public void Execute(object? parameter) => _run();
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    public sealed class RelayCommand<T> : ICommand
    {
        private readonly Action<T?> _run;
        private readonly Func<T?, bool>? _can;
        public event EventHandler? CanExecuteChanged;

        public RelayCommand(Action<T?> run, Func<T?, bool>? can = null)
        {
            _run = run; _can = can;
        }

        public bool CanExecute(object? parameter) => _can?.Invoke((T?)parameter) ?? true;
        public void Execute(object? parameter) => _run((T?)parameter);
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
