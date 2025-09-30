using System;
using System.Linq;
using System.Reflection;
using ReflectionLib;
using MyJsonLib;

namespace ReflectionConsoleApp
{
    class Program
    {
        static void Main(string[] args)
        {
            // Create Clerk
            Clerk clerk = new Clerk("Alice", 1995);
            clerk.Skills.Add("C#");
            clerk.Skills.Add("SQL");

            // Create Manager
            Manager manager = new Manager("Bob", 1980);
            manager.Employees.Add(clerk);

            // Try reflection
            Console.WriteLine("---- Clerk Reflection ----");
            TryReflection(clerk);

            Console.WriteLine("\n---- Manager Reflection ----");
            TryReflection(manager);

            // Serialize
            string jsonClerk = MyJsonConverter.Serialize(clerk);
            Console.WriteLine("\nSerialized Clerk:\n" + jsonClerk);

            string jsonManager = MyJsonConverter.Serialize(manager);
            Console.WriteLine("\nSerialized Manager:\n" + jsonManager);
        }

        public static void TryReflection(object obj)
        {
            if (obj == null) { Console.WriteLine("null"); return; }

            Type start = obj.GetType();
            PrintTypeChain(start, obj);
        }

        private static void PrintTypeChain(Type type, object instance)
        {
            // Print this type
            PrintTypeInfo(type, instance);

            // Walk up until System.Object
            if (type.BaseType != null && type.BaseType != typeof(object))
            {
                Console.WriteLine($"\n-- Base type: {type.BaseType.Name} --");
                PrintTypeChain(type.BaseType, instance);
            }
        }

        private static void PrintTypeInfo(Type type, object instance)
        {
            string kind = type.IsInterface ? "interface"
                       : type.IsAbstract ? "abstract class"
                       : "class";

            Console.WriteLine($"\nType: {type.FullName} ({kind})");

            Console.WriteLine("Properties:");
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                object value = null;
                try
                {
                    if (prop.GetIndexParameters().Length == 0 && prop.CanRead)
                        value = prop.GetValue(instance);
                }
                catch { /* ignore getters that throw */ }

                Console.WriteLine($"  - {prop.Name}: {prop.PropertyType.Name}" +
                                  (value != null ? $" = {FormatValue(value)}" : ""));
            }

            Console.WriteLine("Methods:");
            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var ps = string.Join(", ", m.GetParameters()
                                            .Select(p => $"{p.ParameterType.Name} {p.Name}"));
                Console.WriteLine($"  - {m.ReturnType.Name} {m.Name}({ps})");
            }
        }

        private static string FormatValue(object v)
        {
            if (v == null) return "null";
            if (v is string s) return $"\"{s}\"";
            if (v is System.Collections.IEnumerable e && v is not string)
                return "[" + string.Join(", ", e.Cast<object>().Select(FormatValue)) + "]";
            return v.ToString();
        }
    }
}
