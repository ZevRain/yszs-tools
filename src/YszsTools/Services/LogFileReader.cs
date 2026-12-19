using System.IO;
using System.IO.Compression;
using System.Text;
using YszsTools.Models;

namespace YszsTools.Services;

public static class LogFileReader
{
    static LogFileReader()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static bool IsSupportedFile(string path)
    {
        var name = Path.GetFileName(path);
        return name.EndsWith(".log", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith(".log.gz", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith(".gz", StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryRead(string path, out string text, out string error)
    {
        text = string.Empty;
        error = string.Empty;

        try
        {
            if (!File.Exists(path))
            {
                error = "文件不存在";
                return false;
            }

            if (!IsSupportedFile(path))
            {
                error = "不支持的文件格式（仅支持 .log、.txt、.log.gz）";
                return false;
            }

            var info = new FileInfo(path);
            if (info.Length == 0)
            {
                error = "文件为空";
                return false;
            }

            byte[] bytes;
            if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            {
                using var file = File.OpenRead(path);
                using var gzip = new GZipStream(file, CompressionMode.Decompress);
                using var memory = new MemoryStream();
                gzip.CopyTo(memory);
                bytes = memory.ToArray();
            }
            else
            {
                bytes = File.ReadAllBytes(path);
            }

            if (bytes.Length == 0)
            {
                error = "文件为空";
                return false;
            }

            text = Decode(bytes);
            if (LooksBinary(text))
            {
                error = "不是可读取的文本日志";
                return false;
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or NotSupportedException)
        {
            error = ex.Message;
            return false;
        }
    }

    public static List<LogEntry> Parse(string text)
    {
        var entries = new List<LogEntry>();
        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) is not null)
            entries.Add(LogClassifier.Classify(line));

        return entries;
    }

    private static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

        try
        {
            var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return strictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding("GB18030").GetString(bytes);
        }
    }

    private static bool LooksBinary(string text)
    {
        var length = Math.Min(text.Length, 4096);
        if (length == 0)
            return false;

        var bad = 0;
        for (var i = 0; i < length; i++)
        {
            var c = text[i];
            if (c == '\0' || c == '\uFFFD' || (c < 0x20 && c is not ('\r' or '\n' or '\t')))
                bad++;
        }

        return bad > Math.Max(8, length / 20);
    }
}
