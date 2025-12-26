using ReferenceBoardWpf.Utils;

namespace ReferenceBoardWpf.ViewModels
{
    public sealed class CameraVm : BindableBase
    {
        private double _tx = 200;
        private double _ty = 120;
        private double _scale = 1;

        public double Tx { get => _tx; set => Set(ref _tx, value); }
        public double Ty { get => _ty; set => Set(ref _ty, value); }
        public double Scale { get => _scale; set => Set(ref _scale, value); }
    }
}
