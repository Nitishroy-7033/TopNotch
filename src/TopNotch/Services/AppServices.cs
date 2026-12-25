using TopNotch.Services.Ai;

namespace TopNotch.Services
{
    /// <summary>Everything the sections show, created once and passed to them.</summary>
    public class AppServices
    {
        public AppServices(Settings settings, AiService ai = null, ISystemControls pc = null)
        {
            Settings = settings;
            Timer = new TimerService(settings.TimerMinutes);
            Focus = new FocusService(Timer, settings);
            Tray = new TrayService(settings);
            Controls = new ControlService(pc ?? new WindowsControls());
            Ai = ai ?? AiService.ForThisUser();
        }

        public Settings Settings { get; }
        public TimerService Timer { get; }
        public MediaService Media { get; } = new MediaService();
        public ClipboardService Clipboard { get; } = new ClipboardService();
        public CallService Calls { get; } = new CallService();
        public ControlService Controls { get; }
        public AiService Ai { get; }
        public FocusService Focus { get; }
        public TrayService Tray { get; }
        public GitService Git { get; } = new GitService();
        public ServerService Servers { get; } = new ServerService();

        public void PollGit() => Git.Poll(System.Linq.Enumerable.Select(Ai.Sessions, s => s.Folder));
    }
}
