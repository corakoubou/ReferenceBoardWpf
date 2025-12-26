using System;
using System.Windows;

namespace ReferenceBoardWpf
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // ここが動いてるかを可視化
            //System.Windows.MessageBox.Show("OnStartup に入ったっす");

            var w = new MainWindow();

            // 画面外対策（強制表示）
            w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            w.Topmost = true;

            w.Show();
            w.Activate();

            // Topmost解除（邪魔なら）
            w.Topmost = false;
        }
    }
}
