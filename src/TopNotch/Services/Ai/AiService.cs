using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TopNotch.Services.Ai
{
    public class AiService
    {
        /// <summary>Tools stop and restart between steps. Wait this long before calling a session finished.</summary>
        public static readonly TimeSpan Settle = TimeSpan.FromSeconds(4);
        private readonly IAiReader[] _readers;
        private Dictionary<string, AiState> _before;
        private bool _busy;

        public AiService(params IAiReader[] readers) { _readers = readers; }

        public static AiService ForThisUser()
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return new AiService(new ClaudeReader(home), new CodexReader(home), new CopilotReader(home), new GeminiReader(home));
        }

        public IReadOnlyList<AiSession> Sessions { get; private set; } = new List<AiSession>();
        public bool AnyNeedsYou => Sessions.Any(s => s.State == AiState.NeedsYou);
        public event Action Changed;
        public event Action<AiSession> NeedsYou;
        public event Action<AiSession> Finished;

        /// <summary>Reads files on a background thread, then reports on the caller's (UI) thread.</summary>
        public async void Poll()
        {
            if (_busy) return;
            _busy = true;
            try { Apply(await Task.Run(() => ReadAll(DateTime.UtcNow)), DateTime.UtcNow); }
            catch (Exception ex) { Log.Error("AI", ex); }
            finally { _busy = false; }
        }

        public List<AiSession> ReadAll(DateTime nowUtc)
        {
            var all = new List<AiSession>();
            foreach (var reader in _readers)
            {
                try { all.AddRange(reader.Read(nowUtc)); }
                catch (Exception ex) { Log.Error(reader.Tool, ex); } // one tool's new file format must not hide the others
            }
            return all.OrderBy(s => s.State).ThenByDescending(s => s.SinceUtc).ToList();
        }

        public void Apply(List<AiSession> now, DateTime nowUtc)
        {
            Sessions = now;
            Changed?.Invoke();
            var states = new Dictionary<string, AiState>();
            foreach (var s in now) states[s.Tool + s.Id] = s.State;
            if (_before != null)
                foreach (var s in now)
                {
                    if (!_before.TryGetValue(s.Tool + s.Id, out var old)) old = AiState.Idle;
                    if (s.State == old) continue;
                    if (s.State == AiState.Finished && nowUtc - s.SinceUtc < Settle) { states[s.Tool + s.Id] = old; continue; }
                    if (s.State == AiState.NeedsYou) NeedsYou?.Invoke(s);
                    // A session first seen when already finished was not something the user watched start.
                    else if (s.State == AiState.Finished && (old == AiState.Working || old == AiState.NeedsYou)) Finished?.Invoke(s);
                }
            _before = states;
        }
    }
}
