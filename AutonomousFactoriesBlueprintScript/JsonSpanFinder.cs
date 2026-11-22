using System.Text.Json;

// Locates a property value inside the original JSON text so a patch can replace that span only.
class JsonSpanFinder(string json)
{
    public (int Start, int End) RootObject()
    {
        var start = SkipWs(0);
        if (start >= json.Length || json[start] != '{')
        {
            throw new InvalidOperationException("Root is not a JSON object.");
        }

        return (start, EndOfValue(start));
    }

    public (int Start, int End) PropertyValue(params string[] path)
    {
        var current = RootObject();
        foreach (var name in path)
        {
            current = Child(current.Start, name);
        }

        return current;
    }

    (int Start, int End) Child(int objectStart, string name)
    {
        if (objectStart >= json.Length || json[objectStart] != '{')
        {
            throw new InvalidOperationException($"Expected an object when looking for {name}.");
        }

        var i = objectStart + 1;
        while (true)
        {
            i = SkipWs(i);
            if (i >= json.Length)
            {
                throw new InvalidOperationException($"Unclosed object while looking for {name}.");
            }

            if (json[i] == '}')
            {
                throw new InvalidOperationException($"Missing property {name}.");
            }

            if (json[i] != '"')
            {
                throw new InvalidOperationException($"Expected a property name at index {i}.");
            }

            var keyEnd = EndOfString(i);
            var key = JsonSerializer.Deserialize<string>(json[i..keyEnd])
                ?? throw new InvalidOperationException("Empty property name.");
            i = SkipWs(keyEnd);
            if (i >= json.Length || json[i] != ':')
            {
                throw new InvalidOperationException($"Expected ':' after {key}.");
            }

            i = SkipWs(i + 1);
            var valueEnd = EndOfValue(i);
            if (key == name)
            {
                return (i, valueEnd);
            }

            i = SkipWs(valueEnd);
            if (i < json.Length && json[i] == ',')
            {
                i++;
                continue;
            }

            if (i < json.Length && json[i] == '}')
            {
                throw new InvalidOperationException($"Missing property {name}.");
            }

            throw new InvalidOperationException($"Expected ',' or '}}' after {key}.");
        }
    }

    int SkipWs(int i)
    {
        while (i < json.Length && char.IsWhiteSpace(json[i]))
        {
            i++;
        }

        return i;
    }

    int EndOfValue(int i)
    {
        if (i >= json.Length)
        {
            throw new InvalidOperationException("Expected a JSON value.");
        }

        return json[i] switch
        {
            '"' => EndOfString(i),
            '{' => EndOfContainer(i, '{', '}'),
            '[' => EndOfContainer(i, '[', ']'),
            _ => EndOfLiteral(i),
        };
    }

    int EndOfString(int i)
    {
        var escape = false;
        for (var j = i + 1; j < json.Length; j++)
        {
            var c = json[j];
            if (escape)
            {
                escape = false;
                continue;
            }

            if (c == '\\')
            {
                escape = true;
                continue;
            }

            if (c == '"')
            {
                return j + 1;
            }
        }

        throw new InvalidOperationException("Unclosed string.");
    }

    int EndOfContainer(int i, char open, char close)
    {
        var depth = 0;
        var inString = false;
        var escape = false;
        for (var j = i; j < json.Length; j++)
        {
            var c = json[j];
            if (inString)
            {
                if (escape)
                {
                    escape = false;
                    continue;
                }

                if (c == '\\')
                {
                    escape = true;
                    continue;
                }

                if (c == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (c == '"')
            {
                inString = true;
                continue;
            }

            if (c == open)
            {
                depth++;
                continue;
            }

            if (c == close)
            {
                depth--;
                if (depth == 0)
                {
                    return j + 1;
                }
            }
        }

        throw new InvalidOperationException("Unclosed JSON value.");
    }

    int EndOfLiteral(int i)
    {
        if (StartsWith(i, "true"))
        {
            return i + 4;
        }

        if (StartsWith(i, "false"))
        {
            return i + 5;
        }

        if (StartsWith(i, "null"))
        {
            return i + 4;
        }

        var start = i;
        if (json[i] == '-')
        {
            i++;
        }

        var digits = false;
        while (i < json.Length && char.IsDigit(json[i]))
        {
            digits = true;
            i++;
        }

        if (i < json.Length && json[i] == '.')
        {
            i++;
            while (i < json.Length && char.IsDigit(json[i]))
            {
                digits = true;
                i++;
            }
        }

        if (i < json.Length && (json[i] == 'e' || json[i] == 'E'))
        {
            var exponent = i + 1;
            if (exponent < json.Length && (json[exponent] == '+' || json[exponent] == '-'))
            {
                exponent++;
            }

            var exponentDigits = false;
            while (exponent < json.Length && char.IsDigit(json[exponent]))
            {
                exponentDigits = true;
                exponent++;
            }

            if (exponentDigits)
            {
                i = exponent;
            }
        }

        if (!digits)
        {
            throw new InvalidOperationException($"Expected a JSON value at index {start}.");
        }

        return i;
    }

    bool StartsWith(int i, string word)
    {
        return i + word.Length <= json.Length && json.AsSpan(i, word.Length).SequenceEqual(word);
    }
}
