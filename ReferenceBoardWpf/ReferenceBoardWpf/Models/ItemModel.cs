namespace ReferenceBoardWpf.Models
{
    public sealed class ItemModel
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double W { get; set; }
        public double H { get; set; }
        public int Z { get; set; } = 1;

        public bool Lock { get; set; }
        public bool FlipH { get; set; }
        public bool FlipV { get; set; }

        // 画像本体（base64）
        public string PngBase64 { get; set; } = "";
    }
}
