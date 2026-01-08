using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
namespace RCU.Infrastructure.Helpers
{
    public static class JsonHelper
    {
        #region Serialization

        /// <summary>
        /// Serializes an object to JSON string
        /// </summary>
        public static string Serialize(object obj)
        {
            if (obj == null) return "null";

            var sb = new StringBuilder();
            SerializeValue(obj, sb);
            return sb.ToString();
        }

        /// <summary>
        /// Serializes a dictionary to JSON string
        /// </summary>
        public static string SerializeDictionary(Dictionary<string, object> dict)
        {
            if (dict == null) return "null";

            var sb = new StringBuilder();
            sb.Append("{");

            bool first = true;
            foreach (var kvp in dict)
            {
                if (!first) sb.Append(",");
                first = false;

                sb.Append("\"");
                sb.Append(EscapeString(kvp.Key));
                sb.Append("\":");
                SerializeValue(kvp.Value, sb);
            }

            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// Serializes a list to JSON array string
        /// </summary>
        public static string SerializeList<T>(List<T> list)
        {
            if (list == null) return "null";

            var sb = new StringBuilder();
            sb.Append("[");

            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(",");
                SerializeValue(list[i], sb);
            }

            sb.Append("]");
            return sb.ToString();
        }

        private static void SerializeValue(object value, StringBuilder sb)
        {
            if (value == null)
            {
                sb.Append("null");
                return;
            }

            Type type = value.GetType();

            // String
            if (value is string str)
            {
                sb.Append("\"");
                sb.Append(EscapeString(str));
                sb.Append("\"");
            }
            // Boolean
            else if (value is bool b)
            {
                sb.Append(b ? "true" : "false");
            }
            // Integer types
            else if (value is int || value is long || value is short || value is byte)
            {
                sb.Append(value.ToString());
            }
            // Floating point types
            else if (value is decimal dec)
            {
                sb.Append(dec.ToString(CultureInfo.InvariantCulture));
            }
            else if (value is double d)
            {
                sb.Append(d.ToString(CultureInfo.InvariantCulture));
            }
            else if (value is float f)
            {
                sb.Append(f.ToString(CultureInfo.InvariantCulture));
            }
            // DateTime
            else if (value is DateTime dt)
            {
                sb.Append("\"");
                sb.Append(dt.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture));
                sb.Append("\"");
            }
            // Guid
            else if (value is Guid guid)
            {
                sb.Append("\"");
                sb.Append(guid.ToString());
                sb.Append("\"");
            }
            // Dictionary
            else if (value is Dictionary<string, object> dict)
            {
                sb.Append(SerializeDictionary(dict));
            }
            // Generic List/Array handling
            else if (type.IsArray || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)))
            {
                sb.Append("[");
                var enumerable = value as System.Collections.IEnumerable;
                bool first = true;
                foreach (var item in enumerable)
                {
                    if (!first) sb.Append(",");
                    first = false;
                    SerializeValue(item, sb);
                }
                sb.Append("]");
            }
            // Object with properties (simple POCO)
            else if (type.IsClass)
            {
                sb.Append("{");
                var properties = type.GetProperties();
                bool first = true;
                foreach (var prop in properties)
                {
                    if (!prop.CanRead) continue;

                    object propValue = prop.GetValue(value, null);

                    if (!first) sb.Append(",");
                    first = false;

                    sb.Append("\"");
                    sb.Append(EscapeString(prop.Name));
                    sb.Append("\":");
                    SerializeValue(propValue, sb);
                }
                sb.Append("}");
            }
            else
            {
                // Fallback: treat as string
                sb.Append("\"");
                sb.Append(EscapeString(value.ToString()));
                sb.Append("\"");
            }
        }

        private static string EscapeString(string str)
        {
            if (string.IsNullOrEmpty(str)) return str;

            var sb = new StringBuilder();
            foreach (char c in str)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 32)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("X4"));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        #endregion

        #region Deserialization

        /// <summary>
        /// Deserializes JSON string to Dictionary
        /// </summary>
        public static Dictionary<string, object> DeserializeToDictionary(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            json = json.Trim();
            if (json == "null") return null;

            int index = 0;
            return ParseObject(json, ref index);
        }

        /// <summary>
        /// Deserializes JSON string to a list of dictionaries
        /// </summary>
        public static List<Dictionary<string, object>> DeserializeToList(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            json = json.Trim();
            if (json == "null") return null;

            int index = 0;
            var array = ParseArray(json, ref index);

            var result = new List<Dictionary<string, object>>();
            foreach (var item in array)
            {
                if (item is Dictionary<string, object> dict)
                {
                    result.Add(dict);
                }
            }
            return result;
        }

        /// <summary>
        /// Deserializes JSON to strongly-typed object using reflection
        /// </summary>
        public static T Deserialize<T>(string json) where T : class, new()
        {
            var dict = DeserializeToDictionary(json);
            if (dict == null) return null;

            return MapToObject<T>(dict);
        }

        /// <summary>
        /// Deserializes JSON array to strongly-typed list
        /// </summary>
        public static List<T> DeserializeList<T>(string json) where T : class, new()
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            json = json.Trim();
            if (json == "null") return null;

            int index = 0;
            var array = ParseArray(json, ref index);

            var result = new List<T>();
            foreach (var item in array)
            {
                if (item is Dictionary<string, object> dict)
                {
                    result.Add(MapToObject<T>(dict));
                }
            }
            return result;
        }

        private static T MapToObject<T>(Dictionary<string, object> dict) where T : class, new()
        {
            var obj = new T();
            var type = typeof(T);

            foreach (var kvp in dict)
            {
                // Try exact match first, then case-insensitive
                var prop = type.GetProperty(kvp.Key) ??
                           type.GetProperty(kvp.Key, System.Reflection.BindingFlags.IgnoreCase |
                                                      System.Reflection.BindingFlags.Public |
                                                      System.Reflection.BindingFlags.Instance);

                if (prop != null && prop.CanWrite)
                {
                    try
                    {
                        object value = ConvertValue(kvp.Value, prop.PropertyType);
                        prop.SetValue(obj, value, null);
                    }
                    catch
                    {
                        // Skip properties that can't be set
                    }
                }
            }

            return obj;
        }

        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null) return null;

            // Handle nullable types
            Type underlyingType = Nullable.GetUnderlyingType(targetType);
            if (underlyingType != null)
            {
                targetType = underlyingType;
            }

            if (targetType == typeof(string))
            {
                return value.ToString();
            }
            if (targetType == typeof(int))
            {
                return Convert.ToInt32(value);
            }
            if (targetType == typeof(long))
            {
                return Convert.ToInt64(value);
            }
            if (targetType == typeof(decimal))
            {
                return Convert.ToDecimal(value);
            }
            if (targetType == typeof(double))
            {
                return Convert.ToDouble(value);
            }
            if (targetType == typeof(float))
            {
                return Convert.ToSingle(value);
            }
            if (targetType == typeof(bool))
            {
                if (value is bool b) return b;
                return Convert.ToBoolean(value);
            }
            if (targetType == typeof(DateTime))
            {
                if (value is DateTime dt) return dt;
                return DateTime.Parse(value.ToString(), CultureInfo.InvariantCulture);
            }
            if (targetType == typeof(Guid))
            {
                if (value is Guid g) return g;
                return Guid.Parse(value.ToString());
            }

            return value;
        }

        private static Dictionary<string, object> ParseObject(string json, ref int index)
        {
            var dict = new Dictionary<string, object>();

            SkipWhitespace(json, ref index);
            if (json[index] != '{')
            {
                throw new FormatException($"Expected '{{' at position {index}");
            }
            index++; // Skip '{'

            SkipWhitespace(json, ref index);

            // Empty object
            if (json[index] == '}')
            {
                index++;
                return dict;
            }

            while (true)
            {
                SkipWhitespace(json, ref index);

                // Parse key
                string key = ParseString(json, ref index);

                SkipWhitespace(json, ref index);

                if (json[index] != ':')
                {
                    throw new FormatException($"Expected ':' at position {index}");
                }
                index++; // Skip ':'

                SkipWhitespace(json, ref index);

                // Parse value
                object value = ParseValue(json, ref index);
                dict[key] = value;

                SkipWhitespace(json, ref index);

                if (json[index] == '}')
                {
                    index++;
                    break;
                }

                if (json[index] != ',')
                {
                    throw new FormatException($"Expected ',' or '}}' at position {index}");
                }
                index++; // Skip ','
            }

            return dict;
        }

        private static List<object> ParseArray(string json, ref int index)
        {
            var list = new List<object>();

            SkipWhitespace(json, ref index);
            if (json[index] != '[')
            {
                throw new FormatException($"Expected '[' at position {index}");
            }
            index++; // Skip '['

            SkipWhitespace(json, ref index);

            // Empty array
            if (json[index] == ']')
            {
                index++;
                return list;
            }

            while (true)
            {
                SkipWhitespace(json, ref index);

                object value = ParseValue(json, ref index);
                list.Add(value);

                SkipWhitespace(json, ref index);

                if (json[index] == ']')
                {
                    index++;
                    break;
                }

                if (json[index] != ',')
                {
                    throw new FormatException($"Expected ',' or ']' at position {index}");
                }
                index++; // Skip ','
            }

            return list;
        }

        private static object ParseValue(string json, ref int index)
        {
            SkipWhitespace(json, ref index);

            char c = json[index];

            // String
            if (c == '"')
            {
                return ParseString(json, ref index);
            }
            // Object
            if (c == '{')
            {
                return ParseObject(json, ref index);
            }
            // Array
            if (c == '[')
            {
                return ParseArray(json, ref index);
            }
            // true
            if (json.Substring(index).StartsWith("true"))
            {
                index += 4;
                return true;
            }
            // false
            if (json.Substring(index).StartsWith("false"))
            {
                index += 5;
                return false;
            }
            // null
            if (json.Substring(index).StartsWith("null"))
            {
                index += 4;
                return null;
            }
            // Number
            if (c == '-' || char.IsDigit(c))
            {
                return ParseNumber(json, ref index);
            }

            throw new FormatException($"Unexpected character '{c}' at position {index}");
        }

        private static string ParseString(string json, ref int index)
        {
            if (json[index] != '"')
            {
                throw new FormatException($"Expected '\"' at position {index}");
            }
            index++; // Skip opening quote

            var sb = new StringBuilder();

            while (index < json.Length)
            {
                char c = json[index];

                if (c == '"')
                {
                    index++; // Skip closing quote
                    return sb.ToString();
                }

                if (c == '\\')
                {
                    index++;
                    if (index >= json.Length)
                    {
                        throw new FormatException("Unexpected end of string");
                    }

                    char escaped = json[index];
                    switch (escaped)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (index + 4 >= json.Length)
                            {
                                throw new FormatException("Invalid unicode escape");
                            }
                            string hex = json.Substring(index + 1, 4);
                            int code = int.Parse(hex, NumberStyles.HexNumber);
                            sb.Append((char)code);
                            index += 4;
                            break;
                        default:
                            sb.Append(escaped);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }

                index++;
            }

            throw new FormatException("Unterminated string");
        }

        private static object ParseNumber(string json, ref int index)
        {
            int start = index;
            bool hasDecimal = false;
            bool hasExponent = false;

            // Optional negative sign
            if (json[index] == '-')
            {
                index++;
            }

            // Integer part
            while (index < json.Length && char.IsDigit(json[index]))
            {
                index++;
            }

            // Decimal part
            if (index < json.Length && json[index] == '.')
            {
                hasDecimal = true;
                index++;
                while (index < json.Length && char.IsDigit(json[index]))
                {
                    index++;
                }
            }

            // Exponent part
            if (index < json.Length && (json[index] == 'e' || json[index] == 'E'))
            {
                hasExponent = true;
                index++;
                if (index < json.Length && (json[index] == '+' || json[index] == '-'))
                {
                    index++;
                }
                while (index < json.Length && char.IsDigit(json[index]))
                {
                    index++;
                }
            }

            string numStr = json.Substring(start, index - start);

            if (hasDecimal || hasExponent)
            {
                return decimal.Parse(numStr, CultureInfo.InvariantCulture);
            }

            // Try int first, then long
            if (int.TryParse(numStr, out int intVal))
            {
                return intVal;
            }
            if (long.TryParse(numStr, out long longVal))
            {
                return longVal;
            }

            return decimal.Parse(numStr, CultureInfo.InvariantCulture);
        }

        private static void SkipWhitespace(string json, ref int index)
        {
            while (index < json.Length && char.IsWhiteSpace(json[index]))
            {
                index++;
            }
        }

        #endregion

        #region Helper Methods for D365

        /// <summary>
        /// Gets a string value from dictionary safely
        /// </summary>
        public static string GetString(Dictionary<string, object> dict, string key, string defaultValue = null)
        {
            if (dict == null || !dict.ContainsKey(key)) return defaultValue;
            var value = dict[key];
            return value?.ToString() ?? defaultValue;
        }

        /// <summary>
        /// Gets an integer value from dictionary safely
        /// </summary>
        public static int GetInt(Dictionary<string, object> dict, string key, int defaultValue = 0)
        {
            if (dict == null || !dict.ContainsKey(key)) return defaultValue;
            var value = dict[key];
            if (value == null) return defaultValue;

            if (value is int i) return i;
            if (int.TryParse(value.ToString(), out int result)) return result;
            return defaultValue;
        }

        /// <summary>
        /// Gets a decimal value from dictionary safely
        /// </summary>
        public static decimal GetDecimal(Dictionary<string, object> dict, string key, decimal defaultValue = 0)
        {
            if (dict == null || !dict.ContainsKey(key)) return defaultValue;
            var value = dict[key];
            if (value == null) return defaultValue;

            if (value is decimal d) return d;
            if (decimal.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal result))
                return result;
            return defaultValue;
        }

        /// <summary>
        /// Gets a boolean value from dictionary safely
        /// </summary>
        public static bool GetBool(Dictionary<string, object> dict, string key, bool defaultValue = false)
        {
            if (dict == null || !dict.ContainsKey(key)) return defaultValue;
            var value = dict[key];
            if (value == null) return defaultValue;

            if (value is bool b) return b;
            if (bool.TryParse(value.ToString(), out bool result)) return result;
            return defaultValue;
        }

        /// <summary>
        /// Gets a Guid value from dictionary safely
        /// </summary>
        public static Guid GetGuid(Dictionary<string, object> dict, string key, Guid defaultValue = default)
        {
            if (dict == null || !dict.ContainsKey(key)) return defaultValue;
            var value = dict[key];
            if (value == null) return defaultValue;

            if (value is Guid g) return g;
            if (Guid.TryParse(value.ToString(), out Guid result)) return result;
            return defaultValue;
        }

        /// <summary>
        /// Gets a DateTime value from dictionary safely
        /// </summary>
        public static DateTime? GetDateTime(Dictionary<string, object> dict, string key)
        {
            if (dict == null || !dict.ContainsKey(key)) return null;
            var value = dict[key];
            if (value == null) return null;

            if (value is DateTime dt) return dt;
            if (DateTime.TryParse(value.ToString(), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out DateTime result))
                return result;
            return null;
        }

        /// <summary>
        /// Gets a nested dictionary from dictionary safely
        /// </summary>
        public static Dictionary<string, object> GetObject(Dictionary<string, object> dict, string key)
        {
            if (dict == null || !dict.ContainsKey(key)) return null;
            return dict[key] as Dictionary<string, object>;
        }

        /// <summary>
        /// Gets a list from dictionary safely
        /// </summary>
        public static List<object> GetArray(Dictionary<string, object> dict, string key)
        {
            if (dict == null || !dict.ContainsKey(key)) return null;
            return dict[key] as List<object>;
        }

        /// <summary>
        /// Checks if a key exists and has a non-null value
        /// </summary>
        public static bool HasValue(Dictionary<string, object> dict, string key)
        {
            return dict != null && dict.ContainsKey(key) && dict[key] != null;
        }

        #endregion
    }
}
