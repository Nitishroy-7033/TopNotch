using Tmds.DBus.Protocol;

namespace TopNotch.Services
{
    /// <summary>D-Bus is how Linux programs talk to the desktop and to each other. This is a thin layer over the library.</summary>
    public sealed class Bus
    {
        public delegate void Body(ref MessageWriter w);

        public static readonly Bus Session = new(() => DBusConnection.Session), System = new(() => DBusConnection.System);
        private const string Properties = "org.freedesktop.DBus.Properties";
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(4); // a program that hangs must not stop the notch
        private readonly Func<DBusConnection> _connection;
        private Bus(Func<DBusConnection> connection) { _connection = connection; }

        public Task Call(string service, string path, string face, string method, string signature = null, Body body = null) =>
            _connection().CallMethodAsync(Message(service, path, face, method, signature, body)).WaitAsync(Patience);

        public Task<T> Ask<T>(string service, string path, string face, string method, MessageValueReader<T> read, string signature = null, Body body = null) =>
            _connection().CallMethodAsync(Message(service, path, face, method, signature, body), read, null).WaitAsync(Patience);

        public Task<VariantValue> Get(string service, string path, string face, string property) =>
            Ask(service, path, Properties, "Get", (Message m, object _) => m.GetBodyReader().ReadVariantValue(), "ss", (ref MessageWriter w) => { w.WriteString(face); w.WriteString(property); });

        public Task<Dictionary<string, VariantValue>> GetAll(string service, string path, string face) =>
            Ask(service, path, Properties, "GetAll", (Message m, object _) => m.GetBodyReader().ReadDictionaryOfStringToVariantValue(), "s", (ref MessageWriter w) => w.WriteString(face));

        public Task Set(string service, string path, string face, string property, VariantValue value) =>
            Call(service, path, Properties, "Set", "ssv", (ref MessageWriter w) => { w.WriteString(face); w.WriteString(property); w.WriteVariant(value); });

        public Task<string[]> Services() => _connection().ListServicesAsync().WaitAsync(Patience);

        private MessageBuffer Message(string service, string path, string face, string method, string signature, Body body)
        {
            var w = _connection().GetMessageWriter();
            try
            {
                w.WriteMethodCallHeader(service, path, face, method, signature, MessageFlags.None);
                body?.Invoke(ref w);
                return w.CreateMessage();
            }
            finally { w.Dispose(); }
        }
    }
}
