using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.IO;

namespace Luanti_360_photo.Services;

public sealed record StitchOptions(
    string ScreenshotPath,
    float FovDegrees,
    string PanoramaFilename,
    string ViewsPath
);

public class StitchRunner
{
    private static readonly string BaseDirectory =
        AppContext.BaseDirectory;

    private static readonly string StitchExePath =
        Path.Combine(BaseDirectory, "libs", "stitch.exe");

    public async Task<int> RunAsync(
        StitchOptions options,
        IProgress<string>? progress = null)
    {
        // 実行ファイル確認
        if (!File.Exists(StitchExePath))
            throw new FileNotFoundException(
                "stitch.exe が見つかりません。",
                StitchExePath);

        // 撮影フォルダ確認
        string screenshotPath =
            Path.GetFullPath(options.ScreenshotPath);

        if (!Directory.Exists(screenshotPath))
            throw new DirectoryNotFoundException(
                $"撮影フォルダが見つかりません: {screenshotPath}");

        // views.json確認
        string viewsPath =
            Path.GetFullPath(options.ViewsPath);

        if (!File.Exists(viewsPath))
            throw new FileNotFoundException(
                "views.json が見つかりません。",
                viewsPath);

        // FOV確認
        if (!float.IsFinite(options.FovDegrees) ||
            options.FovDegrees <= 0 ||
            options.FovDegrees >= 180)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options.FovDegrees),
                "FOVは0より大きく180未満にしてください。");
        }

        // 出力先
        string outputPath = Path.GetFullPath(
            options.PanoramaFilename,
            BaseDirectory);

        string? outputDirectory =
            Path.GetDirectoryName(outputPath);

        if (!string.IsNullOrEmpty(outputDirectory))
            Directory.CreateDirectory(outputDirectory);

        // プロセス設定
        var psi = new ProcessStartInfo
        {
            FileName = StitchExePath,
            WorkingDirectory = BaseDirectory,

            UseShellExecute = false,
            CreateNoWindow = true,

            RedirectStandardOutput = true,
            RedirectStandardError = true,

            StandardOutputEncoding = Encoding.GetEncoding(932),
            StandardErrorEncoding = Encoding.GetEncoding(932)
        };

        // 引数
        // ArgumentListを使うことで空白を含むパスにも対応
        psi.ArgumentList.Add("--output");
        psi.ArgumentList.Add(outputPath);

        psi.ArgumentList.Add("--path");
        psi.ArgumentList.Add(screenshotPath);

        psi.ArgumentList.Add("--fov");
        psi.ArgumentList.Add(
            options.FovDegrees.ToString(
                CultureInfo.InvariantCulture));

        psi.ArgumentList.Add("--views");
        psi.ArgumentList.Add(viewsPath);

        using var process = new Process
        {
            StartInfo = psi
        };

        if (!process.Start())
            throw new InvalidOperationException(
                "stitch.exeを起動できませんでした。");

        // 標準出力をリアルタイム取得
        Task stdoutTask = ReadOutputAsync(
            process.StandardOutput,
            progress,
            false);

        // エラー出力をリアルタイム取得
        Task stderrTask = ReadOutputAsync(
            process.StandardError,
            progress,
            true);

        await process.WaitForExitAsync();

        await Task.WhenAll(stdoutTask, stderrTask);

        return process.ExitCode;
    }

    private static async Task ReadOutputAsync(
        StreamReader reader,
        IProgress<string>? progress,
        bool isError)
    {
        while (await reader.ReadLineAsync() is { } line)
        {
            string message = isError
                ? "[ERR] " + line
                : line;

            progress?.Report(message);
        }
    }
}