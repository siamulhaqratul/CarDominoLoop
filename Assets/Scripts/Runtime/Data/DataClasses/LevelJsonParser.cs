using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CarDominoLoop
{
    public class ParsedLevelJsonEntry
    {
        // ================= PUBLIC FIELDS / PROPERTIES ====================

        public string Title { get; set; }
        public int MaxTrack { get; set; }
        public List<List<string>> Columns { get; set; } = new List<List<string>>();
        public List<List<string>> Queue { get; set; } = new List<List<string>>();
        public List<CarLinkPair> Links { get; set; } = new List<CarLinkPair>();
        public List<CarGridCoordinate> MysteryCols { get; set; } = new List<CarGridCoordinate>();
        public List<CarGridCoordinate> MysteryQueue { get; set; } = new List<CarGridCoordinate>();
        public List<CarShutterEntry> Shutters { get; set; } = new List<CarShutterEntry>();
    }

    public static class LevelJsonParser
    {
        // ========================= STATIC METHODS ========================

        public static List<ParsedLevelJsonEntry> ParseLevels(string jsonText)
        {
            if (string.IsNullOrWhiteSpace(jsonText))
            {
                throw new ArgumentException("Levels JSON is empty.");
            }

            Tokenizer tokenizer = new Tokenizer(jsonText);
            object rootObj = tokenizer.ReadValue();
            if (!(rootObj is Dictionary<string, object> rootDict) || !rootDict.TryGetValue("levels", out object levelsObj))
            {
                throw new FormatException("Root JSON must contain a 'levels' array.");
            }

            if (!(levelsObj is List<object> rawLevels))
            {
                throw new FormatException("'levels' must be an array.");
            }

            List<ParsedLevelJsonEntry> result = new List<ParsedLevelJsonEntry>(rawLevels.Count);
            for (int index = 0; index < rawLevels.Count; index++)
            {
                if (!(rawLevels[index] is Dictionary<string, object> levelDict))
                {
                    throw new FormatException($"Level entry at index {index} is not a JSON object.");
                }

                ParsedLevelJsonEntry entry = new ParsedLevelJsonEntry
                {
                    Title = ReadString(levelDict, "title", $"LEVEL {index + 1}"),
                    MaxTrack = ReadInt(levelDict, "maxTrack", 5),
                    Columns = ReadStringGrid(levelDict, "columns"),
                    Queue = ReadStringGrid(levelDict, "queue"),
                    Links = ReadLinkPairs(levelDict, "links"),
                    MysteryCols = ReadCoordList(levelDict, "mysteryCols"),
                    MysteryQueue = ReadCoordList(levelDict, "mysteryQueue"),
                    Shutters = ReadShutters(levelDict, "shutters")
                };

                result.Add(entry);
            }

            return result;
        }

        // ========================= PRIVATE METHODS =======================

        private static string ReadString(Dictionary<string, object> dict, string key, string fallback)
        {
            if (dict.TryGetValue(key, out object val) && val is string strVal)
            {
                return strVal;
            }

            return fallback;
        }

        private static int ReadInt(Dictionary<string, object> dict, string key, int fallback)
        {
            if (dict.TryGetValue(key, out object val) && val is double numVal)
            {
                return (int)Math.Round(numVal);
            }

            return fallback;
        }

        private static List<List<string>> ReadStringGrid(Dictionary<string, object> dict, string key)
        {
            List<List<string>> grid = new List<List<string>>();
            if (!dict.TryGetValue(key, out object rawGrid) || !(rawGrid is List<object> lanes))
            {
                return grid;
            }

            for (int i = 0; i < lanes.Count; i++)
            {
                List<string> laneList = new List<string>();
                if (lanes[i] is List<object> items)
                {
                    for (int j = 0; j < items.Count; j++)
                    {
                        if (items[j] is string colorStr)
                        {
                            laneList.Add(colorStr);
                        }
                    }
                }

                grid.Add(laneList);
            }

            return grid;
        }

        private static List<CarLinkPair> ReadLinkPairs(Dictionary<string, object> dict, string key)
        {
            List<CarLinkPair> pairs = new List<CarLinkPair>();
            if (!dict.TryGetValue(key, out object rawLinks) || !(rawLinks is List<object> linkList))
            {
                return pairs;
            }

            for (int i = 0; i < linkList.Count; i++)
            {
                if (linkList[i] is List<object> pairObjs && pairObjs.Count >= 2)
                {
                    if (TryReadCoord(pairObjs[0], out CarGridCoordinate a) && TryReadCoord(pairObjs[1], out CarGridCoordinate b))
                    {
                        pairs.Add(new CarLinkPair(a.LaneIndex, a.RowIndex, b.LaneIndex, b.RowIndex));
                    }
                }
            }

            return pairs;
        }

        private static List<CarGridCoordinate> ReadCoordList(Dictionary<string, object> dict, string key)
        {
            List<CarGridCoordinate> coords = new List<CarGridCoordinate>();
            if (!dict.TryGetValue(key, out object rawList) || !(rawList is List<object> items))
            {
                return coords;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (TryReadCoord(items[i], out CarGridCoordinate coord))
                {
                    coords.Add(coord);
                }
            }

            return coords;
        }

        private static bool TryReadCoord(object rawCoord, out CarGridCoordinate coord)
        {
            coord = default;
            if (!(rawCoord is List<object> pair) || pair.Count < 2)
            {
                return false;
            }

            if (pair[0] is double laneNum && pair[1] is double rowNum)
            {
                coord = new CarGridCoordinate((int)Math.Round(laneNum), (int)Math.Round(rowNum));
                return true;
            }

            return false;
        }

        private static List<CarShutterEntry> ReadShutters(Dictionary<string, object> dict, string key)
        {
            List<CarShutterEntry> shutters = new List<CarShutterEntry>();
            if (!dict.TryGetValue(key, out object rawMap) || !(rawMap is Dictionary<string, object> map))
            {
                return shutters;
            }

            foreach (KeyValuePair<string, object> kvp in map)
            {
                if (int.TryParse(kvp.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int colIdx)
                    && kvp.Value is string colorStr
                    && CarColorTypeExtensions.TryParseColor(colorStr, out CarColorType unlockColor))
                {
                    shutters.Add(new CarShutterEntry(colIdx, unlockColor));
                }
            }

            shutters.Sort((a, b) => a.ColumnIndex.CompareTo(b.ColumnIndex));
            return shutters;
        }

        private sealed class Tokenizer
        {
            private readonly string _text;
            private int _pos;

            public Tokenizer(string text)
            {
                _text = text;
                _pos = 0;
            }

            public object ReadValue()
            {
                SkipWhitespace();
                if (_pos >= _text.Length)
                {
                    throw new FormatException("Unexpected end of JSON.");
                }

                char ch = _text[_pos];
                if (ch == '{')
                {
                    return ReadObject();
                }

                if (ch == '[')
                {
                    return ReadArray();
                }

                if (ch == '"')
                {
                    return ReadStringToken();
                }

                if (ch == 't' || ch == 'f')
                {
                    return ReadBool();
                }

                if (ch == 'n')
                {
                    ReadNull();
                    return null;
                }

                return ReadNumber();
            }

            private Dictionary<string, object> ReadObject()
            {
                Dictionary<string, object> dict = new Dictionary<string, object>();
                _pos++;
                SkipWhitespace();
                if (_pos < _text.Length && _text[_pos] == '}')
                {
                    _pos++;
                    return dict;
                }

                while (_pos < _text.Length)
                {
                    SkipWhitespace();
                    string key = ReadStringToken();
                    SkipWhitespace();
                    Expect(':');
                    object val = ReadValue();
                    dict[key] = val;
                    SkipWhitespace();
                    if (_pos < _text.Length && _text[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }

                    Expect('}');
                    break;
                }

                return dict;
            }

            private List<object> ReadArray()
            {
                List<object> list = new List<object>();
                _pos++;
                SkipWhitespace();
                if (_pos < _text.Length && _text[_pos] == ']')
                {
                    _pos++;
                    return list;
                }

                while (_pos < _text.Length)
                {
                    list.Add(ReadValue());
                    SkipWhitespace();
                    if (_pos < _text.Length && _text[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }

                    Expect(']');
                    break;
                }

                return list;
            }

            private string ReadStringToken()
            {
                Expect('"');
                StringBuilder sb = new StringBuilder();
                while (_pos < _text.Length)
                {
                    char ch = _text[_pos++];
                    if (ch == '"')
                    {
                        return sb.ToString();
                    }

                    if (ch == '\\' && _pos < _text.Length)
                    {
                        char esc = _text[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            default: sb.Append(esc); break;
                        }
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }

                throw new FormatException("Unterminated JSON string.");
            }

            private double ReadNumber()
            {
                int start = _pos;
                while (_pos < _text.Length)
                {
                    char ch = _text[_pos];
                    if ((ch >= '0' && ch <= '9') || ch == '-' || ch == '+' || ch == '.' || ch == 'e' || ch == 'E')
                    {
                        _pos++;
                    }
                    else
                    {
                        break;
                    }
                }

                string numStr = _text.Substring(start, _pos - start);
                return double.Parse(numStr, CultureInfo.InvariantCulture);
            }

            private bool ReadBool()
            {
                if (_text.Substring(_pos).StartsWith("true", StringComparison.Ordinal))
                {
                    _pos += 4;
                    return true;
                }

                if (_text.Substring(_pos).StartsWith("false", StringComparison.Ordinal))
                {
                    _pos += 5;
                    return false;
                }

                throw new FormatException($"Invalid boolean at position {_pos}.");
            }

            private void ReadNull()
            {
                if (_text.Substring(_pos).StartsWith("null", StringComparison.Ordinal))
                {
                    _pos += 4;
                    return;
                }

                throw new FormatException($"Invalid null at position {_pos}.");
            }

            private void Expect(char expected)
            {
                SkipWhitespace();
                if (_pos >= _text.Length || _text[_pos] != expected)
                {
                    throw new FormatException($"Expected '{expected}' at position {_pos}.");
                }

                _pos++;
            }

            private void SkipWhitespace()
            {
                while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
                {
                    _pos++;
                }
            }
        }
    }
}
