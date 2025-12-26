using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ReferenceBoardWpf.Utils
{
    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _run;
        private bool _busy;

        public event EventHandler? CanExecuteChanged;

        public AsyncRelayCommand(Func<Task> run) => _run = run;

        public bool CanExecute(object? parameter) => !_busy;

        public async void Execute(object? parameter)
        {
            if (_busy) return;
            _busy = true; CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            try { await _run(); }
            finally { _busy = false; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
        }
    }
}
