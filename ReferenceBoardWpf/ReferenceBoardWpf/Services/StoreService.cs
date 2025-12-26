using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using ReferenceBoardWpf.Models;

namespace ReferenceBoardWpf.Services
{
    public sealed class StoreService
    {
        private static readonly JsonSerializerOptions Opt = new()
        {
            WriteIndented = true
        };

        private static string LocalPath
            => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                            "ReferenceBoardWpf", "local_store.json");

        public BoardStore? TryLoadLocal()
        {
            try
            {
                if (!File.Exists(LocalPath)) return null;
                var json = File.ReadAllText(LocalPath);
                return JsonSerializer.Deserialize<BoardStore>(json, Opt);
            }
            catch { return null; }
        }

        public void SaveLocal(BoardStore store)
        {
            try
            {
                var dir = Path.GetDirectoryName(LocalPath)!;
                Directory.CreateDirectory(dir);
                File.WriteAllText(LocalPath, JsonSerializer.Serialize(store, Opt));
            }
            catch { /* ローカル保存失敗は黙殺 */ }
        }

        public async Task SaveJsonAsync(BoardStore store, string path)
        {
            var json = JsonSerializer.Serialize(store, Opt);
            await File.WriteAllTextAsync(path, json);
        }

        public async Task<BoardStore?> LoadJsonAsync(string path)
        {
            try
            {
                var json = await File.ReadAllTextAsync(path);
                return JsonSerializer.Deserialize<BoardStore>(json, Opt);
            }
            catch
            {
                return null;
            }
        }
    }
}
