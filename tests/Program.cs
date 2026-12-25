using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace TopNotch.Tests
{
    [AttributeUsage(AttributeTargets.Method)] public class TestAttribute : Attribute { }

    public static class Check
    {
        public static void Equal<T>(T expected, T actual, string what = "value")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: expected <{expected}> but got <{actual}>");
        }
        public static void True(bool ok, string what) { if (!ok) throw new Exception(what); }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--shots") return Shots.Run(args[1]);
            if (args.Length == 2 && args[0] == "--looks") return Shots.Looks(args[1]);
            if (args.Length == 1 && args[0] == "--real") return RealControls.Run();
            int passed = 0, failed = 0;
            foreach (var m in typeof(Program).Assembly.GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static)).Where(m => m.GetCustomAttribute<TestAttribute>() != null))
            {
                try { m.Invoke(null, null); passed++; Console.WriteLine("pass  " + m.Name); }
                catch (TargetInvocationException e) { failed++; Console.WriteLine("FAIL  " + m.Name + "  " + e.InnerException.Message); }
            }
            Console.WriteLine($"{passed} passed, {failed} failed");
            return failed == 0 ? 0 : 1;
        }

        public static string TempDir() { var d = Path.Combine(Path.GetTempPath(), "TopNotchTests", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
        public static string Put(string root, string path, string text) { var f = Path.Combine(root, path); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, text); return f; }
    }
}
