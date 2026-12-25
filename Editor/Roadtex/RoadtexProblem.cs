using System;
using System.Collections.Generic;

namespace MitarashiDango.RoadAssetGenerator
{
    internal readonly struct RoadtexProblem
    {
        private const string ErrorLinePrefix = "error: ";
        private const string LocationSeparator = ": ";

        public RoadtexProblem(string location, string message)
        {
            Location = location;
            Message = message;
        }

        public string Location { get; }

        public string Message { get; }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Location) ? Message : Location + LocationSeparator + Message;
        }

        public static IReadOnlyList<RoadtexProblem> FromFailedRun(int exitCode, string standardError)
        {
            var problems = new List<RoadtexProblem>();
            foreach (var line in standardError.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (TryParseErrorLine(line, out var problem))
                {
                    problems.Add(problem);
                }
            }
            if (problems.Count > 0)
            {
                return problems;
            }

            var diagnostics = standardError.Trim();
            var message = diagnostics.Length > 0 ? diagnostics : $"roadtex exited with code {exitCode}";
            return new[] { new RoadtexProblem(string.Empty, message) };
        }

        private static bool TryParseErrorLine(string line, out RoadtexProblem problem)
        {
            problem = default;
            if (!line.StartsWith(ErrorLinePrefix, StringComparison.Ordinal))
            {
                return false;
            }
            var separatorIndex = line.IndexOf(LocationSeparator, ErrorLinePrefix.Length, StringComparison.Ordinal);
            if (separatorIndex < 0)
            {
                return false;
            }
            problem = new RoadtexProblem(
                line.Substring(ErrorLinePrefix.Length, separatorIndex - ErrorLinePrefix.Length),
                line.Substring(separatorIndex + LocationSeparator.Length));
            return true;
        }
    }
}
