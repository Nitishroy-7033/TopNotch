using TopNotch.Services.Ai;

namespace TopNotch.Services
{
    /// <summary>Everything the sections show, created once and passed to them.</summary>
    public class AppServices
    {
        public AppServices(Settings settings)
        {
            Settings = settings;
            Timer = new TimerService(settings.TimerMinutes);
            Focus = new FocusService(Timer, settings);
            Tray = new TrayService(settings);
        }

        public Settings Settings { get; }
        public TimerService Timer { get; }
        public MediaService Media { get; } = new();
        public ClipboardService Clipboard { get; } = new();
        public CallService Calls { get; } = new();
        public ControlService Controls { get; } = new(new LinuxControls());
        public AiService Ai { get; } = AiSessions();
        public FocusService Focus { get; }
        public TrayService Tray { get; }
        public GitService Git { get; } = new();
        public ServerService Servers { get; } = new();

        private static AiService AiSessions()
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return new AiService(new ClaudeReader(home, Processes.StartedUtc), new CodexReader(home), new CopilotReader(home), new GeminiReader(home));
        }

        public void PollGit() => Git.Poll(Ai.Sessions.Select(s => s.Folder));
    }
}
