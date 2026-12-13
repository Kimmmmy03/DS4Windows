using System;
using System.Diagnostics;
using System.Threading;

namespace DS4Windows
{
    public sealed class ForzaGameWatcher : IDisposable
    {
        private readonly Func<bool> isRunning;
        private readonly Timer timer;
        private readonly object checkLock = new();
        private bool running;
        private bool disposed;

        public event Action Started;
        public event Action Stopped;

        public ForzaGameWatcher(Func<bool> isRunning = null)
        {
            this.isRunning = isRunning ?? IsGameRunning;
            timer = new Timer(_ => Check(), null, 5000, 5000);
        }

        private static bool IsGameRunning()
        {
            Process[] processes = Process.GetProcessesByName("forzahorizon6");
            try { return processes.Length > 0; }
            finally
            {
                foreach (Process process in processes) process.Dispose();
            }
        }

        public void Check()
        {
            if (!Monitor.TryEnter(checkLock)) return;
            try
            {
                if (disposed) return;
                bool current;
                try { current = isRunning(); }
                catch { return; }
                if (current == running) return;
                running = current;
                if (running) Started?.Invoke();
                else Stopped?.Invoke();
            }
            finally { Monitor.Exit(checkLock); }
        }

        public void Dispose()
        {
            lock (checkLock)
            {
                if (disposed) return;
                disposed = true;
                timer.Dispose();
            }
        }
    }
}
