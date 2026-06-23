using System.Globalization;
using ToPdfNet;

return CommandLine.Run(args);

internal static class CommandLine
{
    public static int Run(string[] args)
    {
        if (args.Length == 0 || Has(args, "--help") || Has(args, "-h"))
        {
            Console.WriteLine(Usage);
            return args.Length == 0 ? 1 : 0;
        }

        try
        {
            var parsed = Parse(args);
            var options = BuildOptions(parsed);
            var pdf = ToPdf.FromHtmlFile(parsed.InputPath, options);

            var outputDirectory = Path.GetDirectoryName(Path.GetFullPath(parsed.OutputPath));
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            File.WriteAllBytes(parsed.OutputPath, pdf);
            Console.WriteLine(Path.GetFullPath(parsed.OutputPath));
            return 0;
        }
        catch (CommandLineException exception)
        {
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine();
            Console.Error.WriteLine(Usage);
            return 2;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or FormatException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static ParsedCommand Parse(string[] args)
    {
        string? input = null;
        string? output = null;
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            if (arg is "-o" or "--output")
            {
                output = RequireValue(args, ref index, arg);
                continue;
            }

            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                var separator = arg.IndexOf('=', StringComparison.Ordinal);
                if (separator > 2)
                {
                    options[arg[..separator]] = arg[(separator + 1)..];
                    continue;
                }

                options[arg] = RequireValue(args, ref index, arg);
                continue;
            }

            if (input is null)
            {
                input = arg;
                continue;
            }

            if (output is null)
            {
                output = arg;
                continue;
            }

            throw new CommandLineException($"Unexpected argument: {arg}");
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            throw new CommandLineException("Input HTML file is required.");
        }

        output ??= Path.ChangeExtension(input, ".pdf");
        return new ParsedCommand(input, output, options);
    }

    private static PdfRenderOptions BuildOptions(ParsedCommand command)
    {
        var options = new PdfRenderOptions
        {
            Title = Get(command, "--title"),
            Author = Get(command, "--author"),
            Subject = Get(command, "--subject"),
            Keywords = Get(command, "--keywords")
        };

        if (Get(command, "--stylesheet") is { } stylesheetPath)
        {
            options.Stylesheet = File.ReadAllText(stylesheetPath);
        }

        if (Get(command, "--page-size") is { } pageSize)
        {
            options.PageSize = ParsePageSize(pageSize);
        }

        if (Get(command, "--margin") is { } margin)
        {
            options.Margin = PdfMargin.FromPoints(ParseLength(margin));
        }

        return options;
    }

    private static string? Get(ParsedCommand command, string key) =>
        command.Options.TryGetValue(key, out var value) ? value : null;

    private static string RequireValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
        {
            throw new CommandLineException($"Option {option} requires a value.");
        }

        index++;
        return args[index];
    }

    private static PdfPageSize ParsePageSize(string value)
    {
        if (value.Equals("a4", StringComparison.OrdinalIgnoreCase))
        {
            return PdfPageSize.A4;
        }

        if (value.Equals("letter", StringComparison.OrdinalIgnoreCase))
        {
            return PdfPageSize.Letter;
        }

        var parts = value.Split(['x'], 2, StringSplitOptions.TrimEntries);
        if (parts.Length == 2)
        {
            return new PdfPageSize(ParseLength(parts[0]), ParseLength(parts[1]));
        }

        throw new FormatException("Page size must be a4, letter, or WIDTHxHEIGHT such as 8.5inx11in.");
    }

    private static double ParseLength(string value)
    {
        value = value.Trim().ToLowerInvariant();
        var unitIndex = value.Length;
        while (unitIndex > 0 && char.IsLetter(value[unitIndex - 1]))
        {
            unitIndex--;
        }

        if (!double.TryParse(value[..unitIndex], NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            throw new FormatException($"Invalid length: {value}");
        }

        return value[unitIndex..] switch
        {
            "" or "pt" => number,
            "px" => number * 0.75,
            "in" => number * 72,
            "cm" => number * 72 / 2.54,
            "mm" => number * 72 / 25.4,
            _ => throw new FormatException($"Unsupported length unit in {value}. Use pt, px, in, cm, or mm.")
        };
    }

    private static bool Has(string[] args, string value) =>
        args.Any(arg => arg.Equals(value, StringComparison.OrdinalIgnoreCase));

    private const string Usage = """
        ToPdfNet CLI

        Usage:
          topdfnet input.html [-o output.pdf] [options]
          dotnet run --project src/ToPdfNet.Cli -- input.html -o output.pdf

        Options:
          -o, --output <path>        Output PDF path. Defaults to input file with .pdf extension.
          --stylesheet <path>        CSS file to apply to the HTML.
          --page-size <value>        a4, letter, or WIDTHxHEIGHT such as 8.5inx11in.
          --margin <value>           Equal page margin, for example 0.5in, 12mm, or 36pt.
          --title <value>            PDF title metadata.
          --author <value>           PDF author metadata.
          --subject <value>          PDF subject metadata.
          --keywords <value>         PDF keywords metadata.
          -h, --help                 Show help.
        """;
}

internal sealed record ParsedCommand(string InputPath, string OutputPath, IReadOnlyDictionary<string, string?> Options);

internal sealed class CommandLineException(string message) : Exception(message);
