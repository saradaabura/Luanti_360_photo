using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace Luanti_360_photo
{ 
    public record RunningAppInfo(
        int ProcessId,
        string ProcessName,
        string Title,
        string FileDescription
);
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Shift-JIS(CP932)などの日本語出力を文字化けさせないための登録
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        }
        public static class AppGlobals
        {
            public static string screenshot_path { get; set; } = "";
            public static float fov_deg { get; set; } = 72.0f;

            public static string panorama_filename { get; set; } = "panorama.png";
        }

        // XAML側で Click="Run_stitch" にしている場合（戻り値を async void に修正）
        private async void Run_stitch(object sender, RoutedEventArgs e)
        {
            OutputTextBox.Clear();
            OutputTextBox.AppendText("実行を開始します...\n");
            await ExecuteStitchAsync();
        }

        // 実際の外部コマンド実行処理（共通化）
        private async Task ExecuteStitchAsync()
        {
            var psi = new ProcessStartInfo
            {
                FileName = "D:\\source\\repos\\Luanti_360_photo\\Luanti_360_photo\\libs\\stitch.exe",
                Arguments = $"--output {AppGlobals.panorama_filename}--path {AppGlobals.screenshot_path} --fov {AppGlobals.fov_deg} --views ./views.json",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.GetEncoding(932), // 文字化け防止
                StandardErrorEncoding = Encoding.GetEncoding(932)
            };

            using var process = new Process { StartInfo = psi };

            process.OutputDataReceived += (s, args) =>
            {
                if (args.Data is not null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        OutputTextBox.AppendText(args.Data + Environment.NewLine);
                        OutputTextBox.ScrollToEnd();
                    });
                }
            };

            process.ErrorDataReceived += (s, args) =>
            {
                if (args.Data is not null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        OutputTextBox.AppendText("[ERR] " + args.Data + Environment.NewLine);
                        OutputTextBox.ScrollToEnd();
                    });
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();
            OutputTextBox.AppendText("完了しました。\n");
        }

        private void OutputTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
        }

        private void Choose_Luanti_window(object sender, RoutedEventArgs e)
        {
        }
        private void screenshot_path_Changed(object sender, TextChangedEventArgs e)
        {
            AppGlobals.screenshot_path = ((TextBox)sender).Text;
        }

        private void FOV_deg_Changed(object sender, TextChangedEventArgs e)
        {
            if (float.TryParse(((TextBox)sender).Text, out float fov))
            {
                AppGlobals.fov_deg = fov;
            }
        }

        private void panorama_filename_Changed(object sender, TextChangedEventArgs e)
        {
            AppGlobals.panorama_filename = ((TextBox)sender).Text;
        }

    }
}
