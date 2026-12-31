using Luanti_360_photo.Services;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.ServerSentEvents;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

namespace Luanti_360_photo;

public partial class MainWindow : Window
{
    private readonly StitchRunner _stitchRunner = new();
    private string _screenshotPath = "";
    private float _fovDegrees = 72.0f;
    private string _panoramaFilename = "panorama.png";

    private readonly GetWindowNameRunner _getwindowname = new();


    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        // CP932対応
        Encoding.RegisterProvider(
            CodePagesEncodingProvider.Instance);
    }


    // =========================
    // パノラマ生成
    // =========================

    private async void Run_stitch(
        object sender,
        RoutedEventArgs e)
    {
        OutputTextBox.Clear();

        AppendOutput("パノラマ生成を開始します...");

        try
        {
            var options = new StitchOptions(
                ScreenshotPath: _screenshotPath,
                FovDegrees: _fovDegrees,
                PanoramaFilename: _panoramaFilename,
                ViewsPath: Path.Combine(
                    AppContext.BaseDirectory,
                    "views.json")
            );

            var progress = new Progress<string>(
                AppendOutput);

            int exitCode = await _stitchRunner.RunAsync(
                options,
                progress);

            if (exitCode == 0)
            {
                AppendOutput("パノラマ生成が完了しました。");
            }
            else
            {
                AppendOutput(
                    $"処理が失敗しました。終了コード: {exitCode}");
            }
        }
        catch (Exception ex)
        {
            AppendOutput("[ERROR] " + ex.Message);
        }
    }


    // =========================
    // ログ表示
    // =========================

    private void AppendOutput(string message)
    {
        OutputTextBox.AppendText(
            message + Environment.NewLine);

        OutputTextBox.ScrollToEnd();
    }

    public class WindowInfo
    {
        public string Title { get; set; } = "";
    }

    // =========================
    // 設定値変更
    // =========================

    private void screenshot_path_Changed(
        object sender,
        TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
            _screenshotPath = textBox.Text.Trim();
    }


    private void FOV_deg_Changed(
        object sender,
        TextChangedEventArgs e)
    {
        if (sender is TextBox textBox &&
            float.TryParse(
                textBox.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out float fov))
        {
            _fovDegrees = fov;
        }
        else
        {
            _fovDegrees = float.NaN;
        }
    }


    private void panorama_filename_Changed(
        object sender,
        TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
            _panoramaFilename = textBox.Text.Trim();
    }


    // =========================
    // Luantiウィンドウ選択
    // =========================

    private async void Choose_Luanti_window(
        object sender,
        RoutedEventArgs e)
    {
        AppendOutput($"現在起動中のウインドウを取得します。");
        var runner = new GetWindowNameRunner();
        IReadOnlyList<string> windowNames =
            await runner.RunAsync();
        string? luantiWindow = windowNames.FirstOrDefault(
        name => name.Contains(
        "Luanti",
        StringComparison.OrdinalIgnoreCase));
        if (luantiWindow == null)
        {
            AppendOutput($"ウインドウが見つかりませんでした。");
        }
        WindowListView.Items.Clear();
        foreach (var name in windowNames)
        {
            WindowListView.Items.Add(new WindowInfo { Title = name });
        }
    }


    private void OutputTextBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
    }
}