using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MitarashiDango.RoadAssetGenerator
{
    internal readonly struct RoadtexProcessOutput
    {
        public RoadtexProcessOutput(int exitCode, string standardOutput, string standardError)
        {
            ExitCode = exitCode;
            StandardOutput = standardOutput;
            StandardError = standardError;
        }

        public int ExitCode { get; }

        public string StandardOutput { get; }

        public string StandardError { get; }
    }

    internal static class RoadtexProcess
    {
        public static RoadtexProcessOutput Run(string executablePath, IEnumerable<string> arguments)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = JoinArguments(arguments),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            using (var process = Process.Start(startInfo))
            {
                // 標準出力と標準エラーを順に読むと、後に読む側のパイプが満杯になった時点で roadtex が停止する。
                var standardOutput = Task.Run(() => process.StandardOutput.ReadToEnd());
                var standardError = Task.Run(() => process.StandardError.ReadToEnd());
                process.WaitForExit();
                return new RoadtexProcessOutput(process.ExitCode, standardOutput.Result, standardError.Result);
            }
        }

        // ProcessStartInfo.ArgumentList は API Compatibility Level が .NET Framework のプロジェクトでは使えないため、
        // Windows のコマンドラインの規則に従って引数を連結する。
        public static string JoinArguments(IEnumerable<string> arguments)
        {
            return string.Join(" ", arguments.Select(QuoteArgument));
        }

        private static string QuoteArgument(string argument)
        {
            if (argument.Length > 0 && argument.IndexOfAny(new[] { ' ', '\t', '"' }) < 0)
            {
                return argument;
            }

            var quoted = new StringBuilder("\"");
            var pendingBackslashes = 0;
            foreach (var character in argument)
            {
                if (character == '\\')
                {
                    pendingBackslashes++;
                    continue;
                }
                if (character == '"')
                {
                    quoted.Append('\\', pendingBackslashes * 2 + 1);
                }
                else
                {
                    quoted.Append('\\', pendingBackslashes);
                }
                quoted.Append(character);
                pendingBackslashes = 0;
            }
            quoted.Append('\\', pendingBackslashes * 2);
            quoted.Append('"');
            return quoted.ToString();
        }
    }
}
