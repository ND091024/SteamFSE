using System;

namespace SteamFSE
{
    // The simulation replaces process/window probes and all Steam launch mechanisms.
    internal static class FocusTests
    {
        internal static int launches, opens, ticks, pid, step;
        internal static uint? game;

        static void Check(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }

        internal static bool Next()
        {
            step++;
            // Start in a game, close Big Picture, exit the game, exit Steam,
            // then start Steam manually. Repeat Home activations throughout.
            pid = step <= 22 ? 71 : step <= 45 ? 0 : 84;
            game = step == 1 ? 22u : 0u;
            if (step == 21) game = null;
            return step % 2 == 0;
        }

        public static void Main()
        {
            Program.HeadlessShellLoop(null, IntPtr.Zero);
            Check(ticks == 27, "Monitor must suspend on exit and resume on user launch");
            Check(launches == 0 && opens == 0, "Resident loop reopened Steam or Big Picture");
            pid = 0;
            new GameExitFocus(IntPtr.Zero).ManualRecovery();
            Check(launches == 1 && opens == 0, "Explicit recovery must still start Steam");
            pid = 99;
            new GameExitFocus(IntPtr.Zero).ManualRecovery();
            Check(launches == 1 && opens == 1, "Explicit recovery must still request Big Picture");

            Check(!SteamController.IsPictureCaption("Steam"), "Desktop title");
            Check(SteamController.IsPictureCaption("Steam Big Picture 모드"), "Mixed title");
            Check(SteamController.IsPictureCaption("스팀 빅픽쳐 모드"), "Korean title");
            Check(GameExitFocus.CandidateScore(false, true, true) == 0, "Reused desktop handle");
            Check(GameExitFocus.CandidateScore(true, false, true) > 0, "New Big Picture");
            IntPtr w = new IntPtr(77), front = IntPtr.Zero;
            IdleGate gate = new IdleGate();
            Check(!gate.Ready(0, w, front) && gate.Ready(3000, w, front), "Debounce");
            gate.Attempt(3000);
            Check(!gate.Ready(6000, w, front) && gate.Ready(9000, w, front), "Retry interval");
            gate.Attempt(9000);
            Check(!gate.Ready(12000, w, front), "Backoff");
            Check(!gate.Ready(76000, w, front), "Recheck on resume");
            Check(!gate.Ready(79000, IntPtr.Zero, front), "Closed window");
            PictureHealth health = new PictureHealth();
            for (int i=1; i<=6; i++) Check(health.Observe(w,0)==(i==6), "Dark threshold");
            Check(!health.Observe(w,-1) && health.Count==0, "Unknown is not black");
            Console.WriteLine("Steam exit, Big Picture exit, game exit, secondary Home, resume, manual recovery and focus checks passed.");
        }
    }
}
