using System.Collections.Generic;

namespace ReferenceBoardWpf.Models
{
    public sealed class BoardStore
    {
        public int ActiveTabIndex { get; set; } = 0;
        public List<TabModel> Tabs { get; set; } = new();
        public CameraModel Camera { get; set; } = new();

        public string? SaveFolder { get; set; }
        public string? SaveFileName { get; set; }
        public bool AutoSaveOn { get; set; } = false;
    }

    public sealed class CameraModel
    {
        public double Tx { get; set; } = 200;
        public double Ty { get; set; } = 120;
        public double Scale { get; set; } = 1;
    }
}
