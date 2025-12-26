using System.Collections.ObjectModel;
using System.Linq;
using ReferenceBoardWpf.Models;
using ReferenceBoardWpf.Utils;

namespace ReferenceBoardWpf.ViewModels
{
    public sealed class TabVm : BindableBase
    {
        private string _name;
        public string Name { get => _name; set => Set(ref _name, value); }

        private bool _isActive;
        public bool IsActive { get => _isActive; set => Set(ref _isActive, value); }

        public ObservableCollection<ItemVm> Items { get; } = new();

        public TabVm(string name) => _name = name;

        public TabVm Clone()
        {
            var t = new TabVm(Name + "（コピー）");
            foreach (var it in Items)
            {
                t.Items.Add(it.Clone());
            }
            return t;
        }

        public TabModel ToModel()
        {
            return new TabModel
            {
                Name = Name,
                Items = Items.Select(i => i.ToModel()).ToList()
            };
        }
    }
}
