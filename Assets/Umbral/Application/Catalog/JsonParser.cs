using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Umbral.Application.Catalog
{
    public enum JsonKind
    {
        Null,
        Bool,
        Number,
        String,
        Array,
        Object
    }

    public sealed class JsonNode
    {
        public JsonKind Kind;
        public bool Bool;
        public double Number;
        public string String;
        public List<JsonNode> Array;
        public Dictionary<string, JsonNode> Object;

        public bool TryObject(out Dictionary<string, JsonNode> value)
        {
            value = Object;
            return Kind == JsonKind.Object && value != null;
        }

        public JsonNode Get(string key)
        {
            if (Kind != JsonKind.Object || Object == null || !Object.TryGetValue(key, out var node))
                return null;
            return node;
        }
    }

    public static class JsonParser
    {
        public static JsonNode Parse(string text)
        {
            if (text == null)
                throw new FormatException("JSON text is null.");
            var parser = new Parser(text);
            var node = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.End)
                throw new FormatException("Trailing data at index " + parser.Index + ".");
            return node;
        }

        sealed class Parser
        {
            readonly string _text;
            int _index;

            public Parser(string text)
            {
                _text = text;
                if (_text.Length > 0 && _text[0] == '\uFEFF')
                    _index = 1;
            }

            public int Index => _index;
            public bool End => _index >= _text.Length;

            public void SkipWhitespace()
            {
                while (_index < _text.Length && char.IsWhiteSpace(_text[_index]))
                    _index++;
            }

            public JsonNode ParseValue()
            {
                SkipWhitespace();
                if (End)
                    throw new FormatException("Unexpected end of JSON.");

                char c = _text[_index];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return new JsonNode { Kind = JsonKind.String, String = ParseString() };
                if (c == 't') return ParseLiteral("true", new JsonNode { Kind = JsonKind.Bool, Bool = true });
                if (c == 'f') return ParseLiteral("false", new JsonNode { Kind = JsonKind.Bool, Bool = false });
                if (c == 'n') return ParseLiteral("null", new JsonNode { Kind = JsonKind.Null });
                if (c == '-' || char.IsDigit(c)) return ParseNumber();
                throw new FormatException("Unexpected character '" + c + "' at index " + _index + ".");
            }

            JsonNode ParseObject()
            {
                Expect('{');
                var map = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
                SkipWhitespace();
                if (TryConsume('}'))
                    return new JsonNode { Kind = JsonKind.Object, Object = map };

                while (true)
                {
                    SkipWhitespace();
                    string key = ParseString();
                    SkipWhitespace();
                    Expect(':');
                    if (map.ContainsKey(key))
                        throw new FormatException("Duplicate key '" + key + "'.");
                    map.Add(key, ParseValue());
                    SkipWhitespace();
                    if (TryConsume('}'))
                        break;
                    Expect(',');
                }

                return new JsonNode { Kind = JsonKind.Object, Object = map };
            }

            JsonNode ParseArray()
            {
                Expect('[');
                var list = new List<JsonNode>();
                SkipWhitespace();
                if (TryConsume(']'))
                    return new JsonNode { Kind = JsonKind.Array, Array = list };

                while (true)
                {
                    list.Add(ParseValue());
                    SkipWhitespace();
                    if (TryConsume(']'))
                        break;
                    Expect(',');
                }

                return new JsonNode { Kind = JsonKind.Array, Array = list };
            }

            JsonNode ParseNumber()
            {
                int start = _index;
                if (TryConsume('-')) { }
                if (End || !char.IsDigit(_text[_index]))
                    throw new FormatException("Invalid number at index " + start + ".");
                if (_text[_index] == '0')
                    _index++;
                else
                    while (!End && char.IsDigit(_text[_index]))
                        _index++;
                if (!End && _text[_index] == '.')
                {
                    _index++;
                    if (End || !char.IsDigit(_text[_index]))
                        throw new FormatException("Invalid fraction at index " + start + ".");
                    while (!End && char.IsDigit(_text[_index]))
                        _index++;
                }
                if (!End && (_text[_index] == 'e' || _text[_index] == 'E'))
                {
                    _index++;
                    if (!End && (_text[_index] == '+' || _text[_index] == '-'))
                        _index++;
                    if (End || !char.IsDigit(_text[_index]))
                        throw new FormatException("Invalid exponent at index " + start + ".");
                    while (!End && char.IsDigit(_text[_index]))
                        _index++;
                }

                string slice = _text.Substring(start, _index - start);
                if (!double.TryParse(slice, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                    throw new FormatException("Invalid number '" + slice + "'.");
                return new JsonNode { Kind = JsonKind.Number, Number = number };
            }

            string ParseString()
            {
                Expect('"');
                var builder = new StringBuilder();
                while (!End)
                {
                    char c = _text[_index++];
                    if (c == '"')
                        return builder.ToString();
                    if (c == '\\')
                    {
                        if (End)
                            throw new FormatException("Unterminated escape.");
                        char e = _text[_index++];
                        switch (e)
                        {
                            case '"':
                            case '\\':
                            case '/':
                                builder.Append(e);
                                break;
                            case 'b': builder.Append('\b'); break;
                            case 'f': builder.Append('\f'); break;
                            case 'n': builder.Append('\n'); break;
                            case 'r': builder.Append('\r'); break;
                            case 't': builder.Append('\t'); break;
                            case 'u':
                                if (_index + 4 > _text.Length)
                                    throw new FormatException("Short unicode escape.");
                                string hex = _text.Substring(_index, 4);
                                _index += 4;
                                if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                                    throw new FormatException("Bad unicode escape.");
                                builder.Append((char)code);
                                break;
                            default:
                                throw new FormatException("Bad escape '\\" + e + "'.");
                        }
                    }
                    else if (c < ' ')
                    {
                        throw new FormatException("Raw control character in string.");
                    }
                    else
                    {
                        builder.Append(c);
                    }
                }

                throw new FormatException("Unterminated string.");
            }

            JsonNode ParseLiteral(string literal, JsonNode node)
            {
                if (_index + literal.Length > _text.Length || _text.Substring(_index, literal.Length) != literal)
                    throw new FormatException("Expected '" + literal + "' at index " + _index + ".");
                _index += literal.Length;
                return node;
            }

            void Expect(char c)
            {
                if (End || _text[_index] != c)
                    throw new FormatException("Expected '" + c + "' at index " + _index + ".");
                _index++;
            }

            bool TryConsume(char c)
            {
                if (End || _text[_index] != c)
                    return false;
                _index++;
                return true;
            }
        }
    }
}
