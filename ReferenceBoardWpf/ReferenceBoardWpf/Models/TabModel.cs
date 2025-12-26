using System.Collections.Generic;

namespace ReferenceBoardWpf.Models
{
    public sealed class TabModel
    {
        public string? Name { get; set; }
        public List<ItemModel> Items { get; set; } = new();
    }
}
