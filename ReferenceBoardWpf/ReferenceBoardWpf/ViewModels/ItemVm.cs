using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using ReferenceBoardWpf.Models;
using ReferenceBoardWpf.Utils;

namespace ReferenceBoardWpf.ViewModels
{
    public sealed class ItemVm : BindableBase
    {
        private double _x, _y, _w = 420, _h = 300;
        private int _z = 1;
        private bool _lock;
        private bool _flipH, _flipV;
        private bool _isSelected;

        public double X { get => _x; set => Set(ref _x, value); }
        public double Y { get => _y; set => Set(ref _y, value); }
        public double W { get => _w; set => Set(ref _w, value); }
        public double H { get => _h; set => Set(ref _h, value); }
        public int Z { get => _z; set => Set(ref _z, value); }

        public bool Lock { get => _lock; set => Set(ref _lock, value); }
        public bool FlipH { get => _flipH; set { if (Set(ref _flipH, value)) Raise(nameof(FlipScaleX)); } }
        public bool FlipV { get => _flipV; set { if (Set(ref _flipV, value)) Raise(nameof(FlipScaleY)); } }

        public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }

        public double FlipScaleX => FlipH ? -1 : 1;
        public double FlipScaleY => FlipV ? -1 : 1;

        // 保存用
        public byte[]? PngBytes { get; private set; }

        private BitmapSource? _bitmap;
        public BitmapSource? Bitmap { get => _bitmap; private set => Set(ref _bitmap, value); }

        public static async Task<ItemVm> CreateFromPngBytesAsync(byte[] bytes)
        {
            // どの画像形式でもPNG化せず、そのまま bytes を読み込む簡易版っす（保存は base64 化）
            // WPFが読めない形式（webpなど）はここで例外になる場合があるっす。
            // その場合は ImageSharp 等でPNG変換する設計に拡張するっす。
            await Task.Yield();

            var bmp = LoadBitmap(bytes);
            var it = new ItemVm();
            it.PngBytes = bytes; // 簡易：元バイトをそのまま保持
            it.Bitmap = bmp;

            // サイズ初期化（大きすぎたら縮める）
            var maxW = 520.0;
            var maxH = 420.0;
            var w = bmp.PixelWidth;
            var h = bmp.PixelHeight;
            var r = Math.Min(Math.Min(maxW / w, maxH / h), 1.0);
            it.W = Math.Max(140, Math.Round(w * r));
            it.H = Math.Max(120, Math.Round(h * r));

            return it;
        }

        private static BitmapSource LoadBitmap(byte[] bytes)
        {
            using var ms = new MemoryStream(bytes);
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.StreamSource = ms;
            bi.EndInit();
            bi.Freeze();
            return bi;
        }

        public ItemVm Clone()
        {
            var c = new ItemVm
            {
                X = X + 24,
                Y = Y + 24,
                W = W,
                H = H,
                Z = Z,
                Lock = Lock,
                FlipH = FlipH,
                FlipV = FlipV,
                PngBytes = PngBytes,
                Bitmap = Bitmap
            };
            return c;
        }

        public ItemModel ToModel()
        {
            return new ItemModel
            {
                X = X,
                Y = Y,
                W = W,
                H = H,
                Z = Z,
                Lock = Lock,
                FlipH = FlipH,
                FlipV = FlipV,
                PngBase64 = PngBytes == null ? "" : Convert.ToBase64String(PngBytes)
            };
        }

        public static ItemVm FromModel(ItemModel m)
        {
            var it = new ItemVm
            {
                X = m.X,
                Y = m.Y,
                W = m.W,
                H = m.H,
                Z = m.Z,
                Lock = m.Lock,
                FlipH = m.FlipH,
                FlipV = m.FlipV
            };

            try
            {
                if (!string.IsNullOrWhiteSpace(m.PngBase64))
                {
                    var bytes = Convert.FromBase64String(m.PngBase64);
                    it.PngBytes = bytes;
                    it.Bitmap = LoadBitmap(bytes);
                }
            }
            catch
            {
                // 壊れた画像は読み飛ばし（表示なし）っす
            }

            return it;
        }
    }
}
