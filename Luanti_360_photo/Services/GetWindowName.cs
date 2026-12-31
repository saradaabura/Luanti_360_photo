using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace Luanti_360_photo.Services;

public class GetWindowNameRunner
{
    private static readonly string BaseDirectory =
        AppContext.BaseDirectory;

    private static readonly string ExePath =
        Path.Combine(BaseDirectory, "libs", "get_window_name.exe");

    public async Task<IReadOnlyList<string>> RunAsync(
        IProgress<string>? progress = null)
    {
        // 実行ファイル確認
        if (!File.Exists(ExePath))
        {
            throw new FileNotFoundException(
                "get_window_name.exe が見つかりません。",
                ExePath);
        }

        // プロセス設定
        var psi = new ProcessStartInfo
        {
            FileName = ExePath,
            WorkingDirectory = BaseDirectory,

            // 引数なし
            UseShellExecute = false,
            CreateNoWindow = true,

            RedirectStandardOutput = true,
            RedirectStandardError = true,

            StandardOutputEncoding = Encoding.GetEncoding(932),
            StandardErrorEncoding = Encoding.GetEncoding(932)
        };

        using var process = new Process
        {
            StartInfo = psi
        };

        if (!process.Start())
        {
            throw new InvalidOperationException(
                "get_window_name.exe を起動できませんでした。");
        }

        // 標準出力・標準エラーを並行して取得
        Task<string> stdoutTask =
            process.StandardOutput.ReadToEndAsync();

        Task<string> stderrTask =
            process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        string stdout = await stdoutTask;
        string stderr = await stderrTask;

        // 終了コード確認
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"get_window_name.exe の実行に失敗しました。\n{stderr}");
        }

        // Python形式のリストを解析
        List<string> names = ParsePythonStringList(stdout);

        // 取得結果を通知
        foreach (string name in names)
        {
            progress?.Report(name);
        }

        return names;
    }

    /// <summary>
    /// Pythonの文字列リスト表現を解析する
    /// 例: ['PowerShell', 'ChatGPT - Google Chrome']
    /// </summary>
    private static List<string> ParsePythonStringList(string input)
    {
        var result = new List<string>();
        int index = 0;

        void SkipWhitespace()
        {
            while (index < input.Length &&
                   char.IsWhiteSpace(input[index]))
            {
                index++;
            }
        }

        SkipWhitespace();

        if (index >= input.Length || input[index++] != '[')
            throw new FormatException("出力形式が不正です。");

        SkipWhitespace();

        if (index < input.Length && input[index] == ']')
            return result;

        while (index < input.Length)
        {
            SkipWhitespace();

            if (index >= input.Length ||
                (input[index] != '\'' && input[index] != '"'))
            {
                throw new FormatException(
                    $"文字列の開始位置が不正です。位置: {index}");
            }

            char quote = input[index++];
            var builder = new StringBuilder();

            while (index < input.Length)
            {
                char c = input[index++];

                if (c == quote)
                    break;

                if (c != '\\')
                {
                    builder.Append(c);
                    continue;
                }

                if (index >= input.Length)
                    throw new FormatException("不完全なエスケープです。");

                char escape = input[index++];

                switch (escape)
                {
                    case '\\': builder.Append('\\'); break;
                    case '\'': builder.Append('\''); break;
                    case '"': builder.Append('"'); break;
                    case 'a': builder.Append('\a'); break;
                    case 'b': builder.Append('\b'); break;
                    case 'f': builder.Append('\f'); break;
                    case 'n': builder.Append('\n'); break;
                    case 'r': builder.Append('\r'); break;
                    case 't': builder.Append('\t'); break;
                    case 'v': builder.Append('\v'); break;

                    case 'x':
                        builder.Append((char)ReadHex(2));
                        break;

                    case 'u':
                        builder.Append((char)ReadHex(4));
                        break;

                    case 'U':
                        {
                            uint codePoint = ReadHex(8);

                            if (codePoint > 0x10FFFF ||
                                codePoint is >= 0xD800 and <= 0xDFFF)
                            {
                                throw new FormatException(
                                    "不正なUnicodeコードポイントです。");
                            }

                            builder.Append(char.ConvertFromUtf32(
                                (int)codePoint));
                            break;
                        }

                    default:
                        // Pythonの不明なエスケープはそのまま保持
                        builder.Append('\\');
                        builder.Append(escape);
                        break;
                }
            }

            result.Add(builder.ToString());

            SkipWhitespace();

            if (index >= input.Length)
                break;

            if (input[index] == ']')
                return result;

            if (input[index] == ',')
            {
                index++;
                SkipWhitespace();

                if (index < input.Length && input[index] == ']')
                    return result;

                continue;
            }

            throw new FormatException(
                $"リストの区切り位置が不正です。位置: {index}");
        }

        throw new FormatException("リストの終了位置が不正です。");

        uint ReadHex(int length)
        {
            if (index + length > input.Length)
                throw new FormatException("Unicodeエスケープが不完全です。");

            string hex = input.Substring(index, length);
            index += length;

            return uint.Parse(
                hex,
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture);
        }
    }
}