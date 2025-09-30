using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace MyJsonLib
{
    public static class MyJsonConverter
    {
        // -------------------------------
        // Serialize
        // -------------------------------
        public static string Serialize<T>(T obj)
        {
            var sb = new StringBuilder();
            SerializeObject(obj, sb);
            return sb.ToString();
        }

        private static void SerializeObject(object obj, StringBuilder sb)
        {
            if (obj == null)
            {
                sb.Append("null");
                return;
            }

            var type = obj.GetType();

            // Primitive + string + decimal
            if (type.IsPrimitive || obj is string || obj is decimal || obj is double || obj is float || obj is bool)
            {
                if (obj is string)
                {
                    sb.Append('"');
                    sb.Append(obj.ToString());
                    sb.Append('"');
                }
                else if (obj is bool b)
                {
                    sb.Append(b ? "true" : "false");
                }
                else
                {
                    sb.Append(Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture));
                }
                return;
            }

            // Collection (e.g. List<T>)
            if (obj is IEnumerable list && obj is not string)
            {
                sb.Append('[');
                bool first = true;
                foreach (var item in list)
                {
                    if (!first) sb.Append(',');
                    SerializeObject(item, sb);
                    first = false;
                }
                sb.Append(']');
                return;
            }

            // Complex object
            sb.Append('{');
            bool firstProp = true;
            foreach (PropertyInfo prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                // Skip read-only props (e.g., Age) and indexers
                if (!prop.CanRead || !prop.CanWrite) continue;
                if (prop.GetIndexParameters().Length > 0) continue;

                if (!firstProp) sb.Append(',');
                sb.Append('"');
                sb.Append(prop.Name);
                sb.Append("\":");
                SerializeObject(prop.GetValue(obj), sb);
                firstProp = false;
            }
            sb.Append('}');
        }

        // -------------------------------
        // Pretty-print (optional)
        // -------------------------------
        public static string SerializePretty<T>(T obj)
        {
            var json = Serialize(obj);
            int indent = 0;
            bool quoted = false;
            var sb = new StringBuilder();

            for (int k = 0; k < json.Length; k++)
            {
                char ch = json[k];
                switch (ch)
                {
                    case '"':
                        sb.Append(ch);
                        // Detect escaped quotes
                        bool escaped = false;
                        for (int i = sb.Length - 2; i >= 0 && sb[i] == '\\'; i--) escaped = !escaped;
                        if (!escaped) quoted = !quoted;
                        break;

                    case '{':
                    case '[':
                        sb.Append(ch);
                        if (!quoted)
                        {
                            sb.Append('\n');
                            indent++;
                            sb.Append(new string(' ', indent * 2));
                        }
                        break;

                    case '}':
                    case ']':
                        if (!quoted)
                        {
                            sb.Append('\n');
                            indent--;
                            sb.Append(new string(' ', Math.Max(0, indent) * 2));
                        }
                        sb.Append(ch);
                        break;

                    case ',':
                        sb.Append(ch);
                        if (!quoted)
                        {
                            sb.Append('\n');
                            sb.Append(new string(' ', Math.Max(0, indent) * 2));
                        }
                        break;

                    case ':':
                        sb.Append(quoted ? ":" : ": ");
                        break;

                    default:
                        sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }

        // -------------------------------
        // Deserialize (basic)
        // -------------------------------
        public static T Deserialize<T>(string json)
        {
            JsonDocument doc = JsonDocument.Parse(json);
            try
            {
                return (T)DeserializeObject(typeof(T), doc.RootElement);
            }
            finally
            {
                doc.Dispose();
            }
        }

        private static object DeserializeObject(Type type, JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Null) return null;

            // Simple types
            if (type == typeof(string)) return element.GetString();
            if (type == typeof(int)) return element.GetInt32();
            if (type == typeof(long)) return element.GetInt64();
            if (type == typeof(bool)) return element.GetBoolean();
            if (type == typeof(double)) return element.GetDouble();
            if (type == typeof(float)) return element.GetSingle();
            if (type == typeof(decimal)) return element.GetDecimal();

            // List<T>
            if (type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type) && element.ValueKind == JsonValueKind.Array)
            {
                Type itemType = type.GetGenericArguments()[0];

                // If property type is an interface like IList<T>, instantiate List<T>
                object listInstance;
                if (type.IsInterface || type.IsAbstract)
                {
                    var concreteListType = typeof(List<>).MakeGenericType(itemType);
                    listInstance = Activator.CreateInstance(concreteListType);
                }
                else
                {
                    listInstance = Activator.CreateInstance(type);
                }

                var addMethod = listInstance.GetType().GetMethod("Add");
                foreach (var item in element.EnumerateArray())
                {
                    var value = DeserializeObject(itemType, item);
                    addMethod.Invoke(listInstance, new[] { value });
                }
                return listInstance;
            }

            // Complex object
            object obj = Activator.CreateInstance(type);

            foreach (PropertyInfo prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!prop.CanWrite) continue;               // skip read-only like Age
                if (prop.GetIndexParameters().Length > 0) continue;

                if (element.ValueKind == JsonValueKind.Object &&
                    element.TryGetProperty(prop.Name, out JsonElement propElem))
                {
                    object value = DeserializeObject(prop.PropertyType, propElem);
                    prop.SetValue(obj, value);
                }
            }

            return obj;
        }
    }
}
