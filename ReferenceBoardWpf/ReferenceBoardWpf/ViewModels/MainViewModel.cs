using Microsoft.Win32;
using ReferenceBoardWpf.Models;
using ReferenceBoardWpf.Services;
using ReferenceBoardWpf.Utils;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Xml.Linq;
using WinForms = System.Windows.Forms;


namespace ReferenceBoardWpf.ViewModels
{
    public sealed class MainViewModel : BindableBase
    {
        private readonly StoreService _store = new StoreService();
        private readonly AutoSaveService _autoSave;

        public ObservableCollection<TabVm> Tabs { get; } = new();

        private TabVm? _activeTab;
        public TabVm? ActiveTab
        {
            get => _activeTab;
            set { Set(ref _activeTab, value); Raise(nameof(MbStatusText)); }
        }

        public CameraVm Camera { get; } = new CameraVm();

        private string? _saveFolder;
        public string? SaveFolder { get => _saveFolder; set => Set(ref _saveFolder, value); }

        private string _saveFileName = "board.json";
        public string SaveFileName { get => _saveFileName; set => Set(ref _saveFileName, value); }

        private bool _autoSaveOn;
        public bool AutoSaveOn
        {
            get => _autoSaveOn;
            set
            {
                if (Set(ref _autoSaveOn, value))
                {
                    _autoSave.Enabled = value;
                    NotifyChangedAndAutoSave("自動保存切替");
                    Raise(nameof(MbStatusText));
                }
            }
        }

        public string MbStatusText
        {
            get
            {
                var tabBytes = ActiveTab?.Items.Sum(i => (long)(i.PngBytes?.Length ?? 0)) ?? 0;
                var allBytes = Tabs.Sum(t => t.Items.Sum(i => (long)(i.PngBytes?.Length ?? 0)));
                return $"このタブ: {BytesToMb(tabBytes):0.0}MB / 全体: {BytesToMb(allBytes):0.0}MB";
            }
        }

        // Commands
        public RelayCommand AddTabCommand { get; }
        public RelayCommand DuplicateTabCommand { get; }
        public RelayCommand DeleteTabCommand { get; }
        public RelayCommand<TabVm> ActivateTabCommand { get; }

        public AsyncRelayCommand AddImagesCommand { get; }
        public AsyncRelayCommand ExportJsonCommand { get; }
        public AsyncRelayCommand ImportJsonCommand { get; }

        public AsyncRelayCommand PickFolderCommand { get; }
        public AsyncRelayCommand SaveNowCommand { get; }

        public RelayCommand<ItemVm> ToggleLockCommand { get; }
        public RelayCommand<ItemVm> BringToFrontCommand { get; }
        public RelayCommand<ItemVm> FlipHCommand { get; }
        public RelayCommand<ItemVm> FlipVCommand { get; }
        public RelayCommand<ItemVm> DeleteItemCommand { get; }

        public MainViewModel()
        {
            _autoSave = new AutoSaveService(async () => await SaveToFolderAsync("自動保存"), debounceMs: 500);

            AddTabCommand = new RelayCommand(AddTab);
            DuplicateTabCommand = new RelayCommand(DuplicateTab);
            DeleteTabCommand = new RelayCommand(DeleteTab);
            ActivateTabCommand = new RelayCommand<TabVm>(t => SetActiveTab(t, true));

            AddImagesCommand = new AsyncRelayCommand(AddImagesByDialogAsync);
            ExportJsonCommand = new AsyncRelayCommand(ExportJsonAsync);
            ImportJsonCommand = new AsyncRelayCommand(ImportJsonAsync);

            PickFolderCommand = new AsyncRelayCommand(PickFolderAsync);
            SaveNowCommand = new AsyncRelayCommand(() => SaveToFolderAsync("手動保存"));

            ToggleLockCommand = new RelayCommand<ItemVm>(it => { if (it == null) return; it.Lock = !it.Lock; NotifyChangedAndAutoSave("ロック切替"); });
            BringToFrontCommand = new RelayCommand<ItemVm>(BringToFront);
            FlipHCommand = new RelayCommand<ItemVm>(it => { if (it == null) return; it.FlipH = !it.FlipH; NotifyChangedAndAutoSave("反転"); });
            FlipVCommand = new RelayCommand<ItemVm>(it => { if (it == null) return; it.FlipV = !it.FlipV; NotifyChangedAndAutoSave("反転"); });
            DeleteItemCommand = new RelayCommand<ItemVm>(it => { if (it == null) return; DeleteItem(it); });

            // 起動時ロード
            LoadOrInit();
        }

        private static double BytesToMb(long bytes) => bytes / (1024.0 * 1024.0);

        private void LoadOrInit()
        {
            var store = _store.TryLoadLocal();
            if (store == null || store.Tabs.Count == 0)
            {
                Tabs.Add(new TabVm("タブ1"));
                SetActiveTab(Tabs[0], save: false);
                SaveLocal();
                return;
            }

            // store -> vm
            Tabs.Clear();
            foreach (var t in store.Tabs)
            {
                var tvm = new TabVm(t.Name ?? "タブ");
                foreach (var it in t.Items)
                {
                    tvm.Items.Add(ItemVm.FromModel(it));
                }
                Tabs.Add(tvm);
            }
            SaveFolder = store.SaveFolder;
            SaveFileName = string.IsNullOrWhiteSpace(store.SaveFileName) ? "board.json" : store.SaveFileName;
            AutoSaveOn = store.AutoSaveOn;

            var activeIdx = Math.Clamp(store.ActiveTabIndex, 0, Math.Max(0, Tabs.Count - 1));
            SetActiveTab(Tabs[activeIdx], save: false);

            Camera.Tx = store.Camera.Tx;
            Camera.Ty = store.Camera.Ty;
            Camera.Scale = store.Camera.Scale <= 0 ? 1 : store.Camera.Scale;

            Raise(nameof(MbStatusText));
        }

        private void SaveLocal()
        {
            var store = ToStore();
            _store.SaveLocal(store);
        }

        private BoardStore ToStore()
        {
            return new BoardStore
            {
                ActiveTabIndex = Tabs.IndexOf(ActiveTab ?? Tabs.First()),
                Tabs = Tabs.Select(t => t.ToModel()).ToList(),
                Camera = new CameraModel { Tx = Camera.Tx, Ty = Camera.Ty, Scale = Camera.Scale },
                SaveFolder = SaveFolder,
                SaveFileName = SaveFileName,
                AutoSaveOn = AutoSaveOn
            };
        }

        public void NotifyChangedAndAutoSave(string reason)
        {
            Raise(nameof(MbStatusText));
            SaveLocal();
            if (AutoSaveOn) _autoSave.Trigger();
        }

        public void CommitAndAutoSave(string reason)
        {
            // 操作確定時にローカル保存＋必要ならフォルダ保存をデバウンスっす
            NotifyChangedAndAutoSave(reason);
        }

        public void ZoomAt(System.Windows.Point worldCanvasPoint, int wheelDelta)
        {
            // この Point は “World(Canvas)”座標（レンダー変換前）なので、カメラ基準で調整っす
            var zoomFactor = Math.Exp(wheelDelta * 0.0012);
            var newScale = Math.Clamp(Camera.Scale * zoomFactor, 0.15, 6.0);

            // 画面上の点をズーム中心に見た目維持：Tx/Ty を補正
            // worldPoint = (screenPoint - T) / S なので、T' = screenPoint - worldPoint * S'
            var screenPoint = worldCanvasPoint; // World上の座標を “スクリーン点” として扱う近似
            var worldX = (screenPoint.X - Camera.Tx) / Camera.Scale;
            var worldY = (screenPoint.Y - Camera.Ty) / Camera.Scale;

            Camera.Scale = newScale;
            Camera.Tx = screenPoint.X - worldX * Camera.Scale;
            Camera.Ty = screenPoint.Y - worldY * Camera.Scale;

            NotifyChangedAndAutoSave("ズーム変更");
        }

        private void SetActiveTab(TabVm t, bool save)
        {
            foreach (var x in Tabs) x.IsActive = false;
            t.IsActive = true;
            ActiveTab = t;
            if (save) NotifyChangedAndAutoSave("タブ切替");
        }

        private void AddTab()
        {
            var name = $"タブ{Tabs.Count + 1}";
            var t = new TabVm(name);
            Tabs.Add(t);
            SetActiveTab(t, save: true);
        }

        private void DuplicateTab()
        {
            if (ActiveTab == null) return;
            var copy = ActiveTab.Clone();
            Tabs.Add(copy);
            SetActiveTab(copy, save: true);
        }

        private void DeleteTab()
        {
            if (Tabs.Count <= 1) { System.Windows.MessageBox.Show("最後の1タブは消せないっす"); return; }
            if (ActiveTab == null) return;

            var idx = Tabs.IndexOf(ActiveTab);
            Tabs.Remove(ActiveTab);
            var next = Tabs[Math.Max(0, idx - 1)];
            SetActiveTab(next, save: true);
        }

        public void SelectItem(ItemVm item)
        {
            if (ActiveTab == null) return;
            foreach (var it in ActiveTab.Items) it.IsSelected = false;
            item.IsSelected = true;
        }

        public void ClearSelection()
        {
            if (ActiveTab == null) return;
            foreach (var it in ActiveTab.Items) it.IsSelected = false;
        }

        public void DeleteSelected()
        {
            if (ActiveTab == null) return;
            var sel = ActiveTab.Items.FirstOrDefault(i => i.IsSelected);
            if (sel == null) return;
            DeleteItem(sel);
        }

        private void DeleteItem(ItemVm it)
        {
            if (ActiveTab == null) return;
            ActiveTab.Items.Remove(it);
            NotifyChangedAndAutoSave("画像削除");
        }

        private void BringToFront(ItemVm? it)
        {
            if (ActiveTab == null || it == null) return;
            var maxZ = ActiveTab.Items.Count == 0 ? 1 : ActiveTab.Items.Max(x => x.Z);
            it.Z = maxZ + 1;
            NotifyChangedAndAutoSave("前面化");
        }

        public async Task AddImagesFromFilesAsync(string[] files)
        {
            if (ActiveTab == null) return;

            var imageFiles = files.Where(f =>
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                return ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif" or ".webp";
            }).ToArray();

            foreach (var f in imageFiles)
            {
                var bytes = await File.ReadAllBytesAsync(f);
                var item = await ItemVm.CreateFromPngBytesAsync(bytes);
                // 追加位置は画面中央付近（簡易）
                item.X = 200;
                item.Y = 120;
                item.Z = (ActiveTab.Items.Count == 0 ? 1 : ActiveTab.Items.Max(x => x.Z)) + 1;
                ActiveTab.Items.Add(item);
                SelectItem(item);
            }

            NotifyChangedAndAutoSave("画像追加");
        }

        private async Task AddImagesByDialogAsync()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp",
                Multiselect = true
            };
            if (dlg.ShowDialog() == true)
            {
                await AddImagesFromFilesAsync(dlg.FileNames);
            }
        }

        private async Task ExportJsonAsync()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON|*.json",
                FileName = $"board_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.json"
            };
            if (dlg.ShowDialog() == true)
            {
                var store = ToStore();
                await _store.SaveJsonAsync(store, dlg.FileName);
            }
        }

        private async Task ImportJsonAsync()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "JSON|*.json", Multiselect = false };
            if (dlg.ShowDialog() == true)
            {
                var store = await _store.LoadJsonAsync(dlg.FileName);
                if (store == null) return;

                Tabs.Clear();
                foreach (var t in store.Tabs)
                {
                    var tvm = new TabVm(t.Name ?? "タブ");
                    foreach (var it in t.Items) tvm.Items.Add(ItemVm.FromModel(it));
                    Tabs.Add(tvm);
                }
                if (Tabs.Count == 0) Tabs.Add(new TabVm("タブ1"));
                SetActiveTab(Tabs[Math.Clamp(store.ActiveTabIndex, 0, Tabs.Count - 1)], save: false);

                Camera.Tx = store.Camera.Tx;
                Camera.Ty = store.Camera.Ty;
                Camera.Scale = store.Camera.Scale <= 0 ? 1 : store.Camera.Scale;

                SaveFolder = store.SaveFolder;
                SaveFileName = string.IsNullOrWhiteSpace(store.SaveFileName) ? "board.json" : store.SaveFileName;
                AutoSaveOn = store.AutoSaveOn;

                NotifyChangedAndAutoSave("インポート");
            }
        }

        private Task PickFolderAsync()
        {
            // WinForms FolderBrowserDialog を使用（csprojの UseWindowsForms=true が必要っす）
            using var dlg = new System.Windows.Forms.FolderBrowserDialog();
            dlg.Description = "保存先フォルダを選んでほしいっす";
            dlg.UseDescriptionForTitle = true;

            var res = dlg.ShowDialog();
            if (res == System.Windows.Forms.DialogResult.OK)
            {
                SaveFolder = dlg.SelectedPath;
                // ファイル名も簡易で聞く
                var name = Microsoft.VisualBasic.Interaction.InputBox("保存するJSONファイル名（例：board.json）", "保存ファイル名", SaveFileName);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    var n = name.Trim();
                    if (!n.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) n += ".json";
                    SaveFileName = n;
                }
                NotifyChangedAndAutoSave("保存先設定");
            }
            return Task.CompletedTask;
        }

        private async Task SaveToFolderAsync(string reason)
        {
            if (string.IsNullOrWhiteSpace(SaveFolder))
            {
                // 保存先未設定なら何もしない
                return;
            }
            try
            {
                Directory.CreateDirectory(SaveFolder!);
                var path = Path.Combine(SaveFolder!, string.IsNullOrWhiteSpace(SaveFileName) ? "board.json" : SaveFileName);
                var store = ToStore();
                await _store.SaveJsonAsync(store, path);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("保存に失敗したっす: " + ex.Message);
            }
        }
    }
}
