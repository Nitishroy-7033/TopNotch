using System;

namespace TopNotch.Services.Ai
{
    /// <summary>Ordered by how much the user cares, most first.</summary>
    public enum AiState { NeedsYou, Working, Finished, Idle }

    public class AiSession
    {
        public string Tool;
        public string Id;
        public string Project;
        /// <summary>Full path of the project, when known.</summary>
        public string Folder;
        /// <summary>Opens this exact chat, when the tool has such a link.</summary>
        public string Link;
        public int Pid;
        public AiState State;
        public string Detail;
        public DateTime SinceUtc;

        public string StateText
        {
            get
            {
                switch (State)
                {
                    case AiState.NeedsYou: return "Needs you" + (Detail == null ? "" : ": " + Detail);
                    case AiState.Working: return "Working";
                    case AiState.Finished: return "Finished";
                    default: return "Idle";
                }
            }
        }
    }
}
