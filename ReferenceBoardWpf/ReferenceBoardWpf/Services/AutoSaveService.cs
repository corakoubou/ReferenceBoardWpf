using System;
using System.Threading;

namespace ReferenceBoardWpf.Services
{
    public sealed class AutoSaveService
    {
        private readonly Func<System.Threading.Tasks.Task> _save;
        private readonly int _debounceMs;
        private System.Threading.Timer? _timer;

        public bool Enabled { get; set; }

        public AutoSaveService(Func<System.Threading.Tasks.Task> save, int debounceMs = 500)
        {
            _save = save;
            _debounceMs = debounceMs;
        }

        public void Trigger()
        {
            if (!Enabled) return;
            _timer?.Dispose();
            _timer = new System.Threading.Timer(async _ =>
            {
                try { await _save(); } catch { }
            }, null, _debounceMs, Timeout.Infinite);
        }
    }
}
