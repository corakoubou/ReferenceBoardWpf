using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using ReferenceBoardWpf.ViewModels;

namespace ReferenceBoardWpf
{
    public partial class MainWindow : Window
    {
        private bool _spaceDown = false;

        // ドラッグ操作状態
        private enum DragMode { None, Pan, MoveItem, ResizeItem }
        private DragMode _mode = DragMode.None;

        private System.Windows.Point _startClient;
        private double _startTx, _startTy;
        private double _startX, _startY, _startW, _startH;
        private ItemVm? _dragItem;

        public MainWindow()
        {
            InitializeComponent();
            //DataContext = new ReferenceBoardWpf.ViewModels.MainViewModel();

            // XAML内 Converter を使うため、ここで Resource 登録っす
            Resources["BoolToVis"] = new Converters.BoolToVisibilityConverter();
            Resources["BoolToSelBorder"] = new Converters.BoolToSelectedBorderConverter();
            Resources["BoolToTabBg"] = new Converters.BoolToTabBackgroundConverter();
            Resources["BoolToTabBorder"] = new Converters.BoolToTabBorderConverter();
        }

        private MainViewModel Vm => (MainViewModel)DataContext;

        private void Window_PreviewDragOver(object sender, System.Windows.DragEventArgs e)
        {
            e.Effects = System.Windows.DragDropEffects.Copy;
            e.Handled = true;
        }

        private async void Window_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                await Vm.AddImagesFromFilesAsync(files);
            }
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Space) _spaceDown = true;

            if (e.Key == Key.Delete || e.Key == Key.Back)
            {
                Vm.DeleteSelected();
            }
        }

        private void Window_KeyUp(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Space) _spaceDown = false;
        }

        private void World_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            // カーソル位置中心ズーム
            var pos = e.GetPosition(World);
            Vm.ZoomAt(pos, e.Delta);
        }

        private void World_MouseDown(object sender, MouseButtonEventArgs e)
        {
            World.CaptureMouse();
            _startClient = e.GetPosition(this);

            // パン
            if (_spaceDown && e.ChangedButton == MouseButton.Left)
            {
                _mode = DragMode.Pan;
                _startTx = Vm.Camera.Tx;
                _startTy = Vm.Camera.Ty;
                return;
            }

            // ヒットテスト：Item Border の DataContext（ItemVm）を拾う
            var fe = e.OriginalSource as FrameworkElement;
            var item = fe?.DataContext as ItemVm;

            if (item != null)
            {
                Vm.SelectItem(item);

                if (item.Lock) { _mode = DragMode.None; return; }

                // resize handle 判定：右下近辺を掴んだら Resize
                var pInItem = e.GetPosition(fe);
                bool nearHandle = pInItem.X >= fe.ActualWidth - 26 && pInItem.Y >= fe.ActualHeight - 26;

                _dragItem = item;
                _startX = item.X; _startY = item.Y;
                _startW = item.W; _startH = item.H;

                _mode = nearHandle ? DragMode.ResizeItem : DragMode.MoveItem;
            }
            else
            {
                Vm.ClearSelection();
                _mode = DragMode.None;
            }
        }

        private void World_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_mode == DragMode.None) return;
            var cur = e.GetPosition(this);

            var dx = cur.X - _startClient.X;
            var dy = cur.Y - _startClient.Y;

            if (_mode == DragMode.Pan)
            {
                Vm.Camera.Tx = _startTx + dx;
                Vm.Camera.Ty = _startTy + dy;
                Vm.NotifyChangedAndAutoSave("パン移動");
                return;
            }

            if (_dragItem == null) return;

            // world座標に変換
            var wdx = dx / Vm.Camera.Scale;
            var wdy = dy / Vm.Camera.Scale;

            if (_mode == DragMode.MoveItem)
            {
                _dragItem.X = _startX + wdx;
                _dragItem.Y = _startY + wdy;
                Vm.NotifyChangedAndAutoSave("画像移動");
            }
            else if (_mode == DragMode.ResizeItem)
            {
                _dragItem.W = Math.Max(80, _startW + wdx);
                _dragItem.H = Math.Max(80, _startH + wdy);
                Vm.NotifyChangedAndAutoSave("リサイズ");
            }
        }

        private void World_MouseUp(object sender, MouseButtonEventArgs e)
        {
            World.ReleaseMouseCapture();
            _mode = DragMode.None;
            _dragItem = null;

            Vm.CommitAndAutoSave("操作確定");
        }
    }
}
