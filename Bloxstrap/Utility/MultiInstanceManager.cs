using System.Threading;

namespace Bloxstrap.Utility
{
    public static class MultiInstanceManager
    {
        private const string HostLockName = "MultiInstanceHost";
        private const string ReadyEventName = "Graphstrap-MultiInstanceReady";

        public static void EnsureHostRunning()
        {
            const string LOG_IDENT = "MultiInstanceManager::EnsureHostRunning";

            if (Utilities.DoesMutexExist($"{App.ProjectName}-{HostLockName}"))
            {
                App.Logger.WriteLine(LOG_IDENT, "Multi-instance host is already running");
                return;
            }

            try
            {
                using var readyEvent = new EventWaitHandle(false, EventResetMode.ManualReset, ReadyEventName);
                readyEvent.Reset();

                Process.Start(new ProcessStartInfo
                {
                    FileName = Paths.Application,
                    Arguments = "-multiinstance",
                    UseShellExecute = false
                });

                bool signaled = readyEvent.WaitOne(2500);
                App.Logger.WriteLine(LOG_IDENT, $"Multi-instance host launch signaled={signaled}");
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public static void RunHost()
        {
            const string LOG_IDENT = "MultiInstanceManager::RunHost";

            using var hostLock = new InterProcessLock(HostLockName);
            if (!hostLock.IsAcquired)
            {
                App.Logger.WriteLine(LOG_IDENT, "Another multi-instance host already owns the lock");
                return;
            }

            Mutex? singletonMutex = null;
            EventWaitHandle? singletonEvent = null;

            try
            {
                singletonMutex = new Mutex(true, "ROBLOX_singletonMutex", out bool mutexCreated);
                singletonEvent = new EventWaitHandle(false, EventResetMode.ManualReset, "ROBLOX_singletonEvent", out bool eventCreated);

                App.Logger.WriteLine(LOG_IDENT, $"Acquired Roblox singleton locks (mutexCreated={mutexCreated}, eventCreated={eventCreated})");

                try
                {
                    using var readyEvent = EventWaitHandle.OpenExisting(ReadyEventName);
                    readyEvent.Set();
                }
                catch
                {
                    // No waiter open
                }

                // Grace period for initial RobloxPlayerBeta process to start
                DateTime graceDeadline = DateTime.UtcNow.AddSeconds(20);

                while (true)
                {
                    Thread.Sleep(2000);

                    bool robloxRunning = Utilities.GetProcessesSafe().Any(p =>
                        p.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase));

                    if (robloxRunning)
                    {
                        graceDeadline = DateTime.UtcNow.AddSeconds(6);
                        continue;
                    }

                    if (DateTime.UtcNow > graceDeadline)
                        break;
                }

                App.Logger.WriteLine(LOG_IDENT, "No Roblox instances running; releasing multi-instance locks");
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
            }
            finally
            {
                try { singletonMutex?.ReleaseMutex(); } catch { }
                singletonMutex?.Dispose();
                singletonEvent?.Dispose();
            }
        }
    }
}
