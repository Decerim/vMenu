using System.Text;

namespace vMenu.Enhanced.Localization;

/// <summary>Turns a vMenu message into what lation_ui's notify event takes. vMenu's strings carry GTA text
/// tokens such as ~y~, and lation_ui only understands Markdown, so they are translated on the way out.</summary>
public static class LationNotification
{
    public const string Resource = "lation_ui";

    public const string Event = "lation_ui:notify";

    private const string DefaultTitle = "vMenu Enhanced";

    // Invisible, and enough to stop the characters around it from being read as Markdown.
    private const char Break = '\u200B';

    /// <summary>Position and size are left out on purpose, so lation_ui's own settings decide those.</summary>
    public static Dictionary<string, object?> Build(string style, string text, int durationMs, string? source)
    {
        var title = string.IsNullOrWhiteSpace(source) ? DefaultTitle : ToMarkdown(source!);
        var message = ToMarkdown(text);

        return new Dictionary<string, object?>
        {
            // The same message again restarts the one on screen instead of stacking a copy under it.
            ["id"] = $"vmenu:{style}:{title}:{message}",
            ["title"] = title,
            ["message"] = message,
            ["type"] = style,
            ["duration"] = durationMs,
        };
    }

    /// <summary>lation_ui has no inline colours, so coloured and ~h~ text both come out bold.</summary>
    public static string ToMarkdown(string text)
    {
        var output = new StringBuilder(text.Length + 16);
        var run = new StringBuilder();
        var runBold = false;
        var coloured = false;
        var heavy = false;

        void Flush()
        {
            AppendRun(output, run.ToString(), runBold);
            run.Clear();
        }

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            if (character == '~' && TokenEnd(text, index) is var end and > 0)
            {
                switch (text.Substring(index + 1, end - index - 1).ToLowerInvariant())
                {
                    case "n":
                        run.Append('\n');
                        break;
                    case "s":
                        coloured = false;
                        heavy = false;
                        break;
                    case "h":
                        heavy = !heavy;
                        break;
                    case "w":
                        coloured = false;
                        break;
                    case "r" or "g" or "b" or "y" or "o" or "p" or "c" or "m" or "u":
                        coloured = true;
                        break;
                }

                index = end;
                continue;
            }

            // Compared per character rather than per token, so two colours side by side stay one bold run.
            if (runBold != (coloured || heavy))
            {
                Flush();
                runBold = !runBold;
            }

            run.Append(character);
        }

        Flush();

        return output.ToString();
    }

    private static int TokenEnd(string text, int start)
    {
        for (var index = start + 1; index < text.Length; index++)
        {
            var character = text[index];

            if (character == '~')
            {
                return index;
            }

            if (character is not ((>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '_'))
            {
                return -1;
            }
        }

        return -1;
    }

    // Markdown bold neither spans lines nor allows a space just inside its markers.
    private static void AppendRun(StringBuilder output, string run, bool bold)
    {
        var lines = run.Split('\n');

        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0)
            {
                output.Append('\n');
            }

            var line = lines[index];
            var content = line.Trim();

            if (!bold || content.Length == 0)
            {
                AppendLiteral(output, line);
                continue;
            }

            var lead = line.IndexOf(content, StringComparison.Ordinal);

            output.Append(line, 0, lead).Append("**");
            AppendLiteral(output, content);
            output.Append("**").Append(line, lead + content.Length, line.Length - lead - content.Length);
        }
    }

    // Names and private messages are typed by players. Left alone, ![](url) would make every reader's game
    // load that address. lation_ui documents no escape character, so lookalikes and a break stand in for one.
    private static void AppendLiteral(StringBuilder output, string text)
    {
        foreach (var character in text)
        {
            switch (character)
            {
                case '*':
                    output.Append('\u2217');
                    break;
                case '`':
                    output.Append('\u02CB');
                    break;
                case '[':
                    output.Append(Break).Append(character);
                    break;
                case '#' when output.Length == 0 || output[output.Length - 1] is '\n' or '#':
                    output.Append(Break).Append(character);
                    break;
                default:
                    output.Append(character);
                    break;
            }
        }
    }
}
