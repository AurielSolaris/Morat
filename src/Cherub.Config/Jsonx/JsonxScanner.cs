namespace Cherub.Config.Jsonx;

/// <summary>
/// Splits JSONX text into its top-level object spans.
/// </summary>
/// <remarks>
/// The JSON readers in the BCL reject a second top-level value, so JSONL cannot be read by
/// handing them the whole file. Splitting first means each document is still parsed by the
/// real parser; this only has to find the boundaries, which requires tracking strings,
/// escapes, and comments so a brace inside them is not mistaken for structure.
/// </remarks>
public static class JsonxScanner
{
    public static List<string> Split(string text)
    {
        var spans = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            return spans;
        }

        var depth = 0;
        var start = -1;
        var inString = false;
        var escaped = false;
        var lineComment = false;
        var blockComment = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var next = i + 1 < text.Length ? text[i + 1] : '\0';

            if (lineComment)
            {
                if (c is '\n')
                {
                    lineComment = false;
                }

                continue;
            }

            if (blockComment)
            {
                if (c == '*' && next == '/')
                {
                    blockComment = false;
                    i++;
                }

                continue;
            }

            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (c == '\\')
                {
                    escaped = true;
                }
                else if (c == '"')
                {
                    inString = false;
                }

                continue;
            }

            switch (c)
            {
                case '/' when next == '/':
                    lineComment = true;
                    i++;
                    continue;
                case '/' when next == '*':
                    blockComment = true;
                    i++;
                    continue;
                case '"':
                    inString = true;
                    continue;
                case '{' or '[':
                    if (depth == 0)
                    {
                        if (c == '[')
                        {
                            throw new JsonxException("Top-level values must be objects; found an array.");
                        }

                        start = i;
                    }

                    depth++;
                    continue;
                case '}' or ']':
                    depth--;
                    if (depth == 0 && start >= 0)
                    {
                        spans.Add(text[start..(i + 1)]);
                        start = -1;
                    }
                    else if (depth < 0)
                    {
                        throw new JsonxException($"Unbalanced '{c}' at position {i}.");
                    }

                    continue;
                default:
                    if (depth == 0 && !char.IsWhiteSpace(c))
                    {
                        throw new JsonxException(
                            $"Top-level values must be objects; found '{c}' at position {i}.");
                    }

                    continue;
            }
        }

        if (depth != 0 || inString || blockComment)
        {
            throw new JsonxException("Unexpected end of input: a value was left unclosed.");
        }

        return spans;
    }
}
