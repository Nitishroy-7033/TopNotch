using System.Text.Json;

// The shared files use the JSON class of .NET Framework. This is the small part of it that they need.
namespace System.Web.Script.Serialization
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class ScriptIgnoreAttribute : Attribute { }

    public class JavaScriptSerializer
    {
        private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };

        public int MaxJsonLength { get; set; }

        public T Deserialize<T>(string text)
        {
            try { return JsonSerializer.Deserialize<T>(text, Options); }
            catch (JsonException ex) { throw new ArgumentException("Not valid JSON", ex); }
        }

        public object DeserializeObject(string text)
        {
            try { using var d = JsonDocument.Parse(text); return Plain(d.RootElement); }
            catch (JsonException ex) { throw new ArgumentException("Not valid JSON", ex); }
        }

        public string Serialize(object o) => JsonSerializer.Serialize(
            o.GetType().GetProperties().Where(p => p.GetSetMethod() != null && !p.GetGetMethod().IsStatic && !p.IsDefined(typeof(ScriptIgnoreAttribute), true)).ToDictionary(p => p.Name, p => p.GetValue(o)), Options);

        private static object Plain(JsonElement e) => e.ValueKind switch
        {
            JsonValueKind.Object => Members(e),
            JsonValueKind.Array => e.EnumerateArray().Select(Plain).ToArray(),
            JsonValueKind.String => e.GetString(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number => e.TryGetInt32(out var i) ? (object)i : e.TryGetInt64(out var l) ? (object)l : e.GetDouble(),
            _ => null
        };

        private static Dictionary<string, object> Members(JsonElement e)
        {
            var d = new Dictionary<string, object>();
            foreach (var p in e.EnumerateObject()) d[p.Name] = Plain(p.Value); // a repeated name: the last one counts
            return d;
        }
    }
}
