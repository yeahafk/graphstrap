using System.Runtime.InteropServices;
using System.Threading;

namespace Bloxstrap.Utility
{
    public static class MultiInstanceManager
    {
        private const string HostLockName = "MultiInstanceHost";
        private const string ReadyEventName = "Graphstrap-MultiInstanceReady";

        private const int SystemHandleInformation = 16;
        private const int ObjectNameInformation = 1;
        private const int ObjectTypeInformation = 2;
        private const uint STATUS_INFO_LENGTH_MISMATCH = 0xC0000004;
        private const uint PROCESS_DUP_HANDLE = 0x0040;
        private const uint DUPLICATE_SAME_ACCESS = 0x00000002;
        private const uint DUPLICATE_CLOSE_SOURCE = 0x00000001;
        private const uint FILE_TYPE_PIPE = 0x0003;

        [DllImport("ntdll.dll")]
        private static extern uint NtQuerySystemInformation(int SystemInformationClass, IntPtr SystemInformation, int SystemInformationLength, out int ReturnLength);

        [DllImport("ntdll.dll")]
        private static extern uint NtQueryObject(IntPtr Handle, int ObjectInformationClass, IntPtr ObjectInformation, int ObjectInformationLength, out int ReturnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DuplicateHandle(IntPtr hSourceProcessHandle, IntPtr hSourceHandle, IntPtr hTargetProcessHandle, out IntPtr lpTargetHandle, uint dwDesiredAccess, bool bInheritHandle, uint dwOptions);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern uint GetFileType(IntPtr hFile);

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_HANDLE_TABLE_ENTRY_INFO
        {
            public ushort UniqueProcessId;
            public ushort CreatorBackTraceIndex;
            public byte ObjectTypeIndex;
            public byte HandleAttributes;
            public ushort HandleValue;
            public IntPtr Object;
            public uint GrantedAccess;
        }

        public static void EnsureHostRunning()
        {
            const string LOG_IDENT = "MultiInstanceManager::EnsureHostRunning";

            // Strip any singleton handles from already-running Roblox processes first
            CloseExistingRobloxSingletonHandles();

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

            var heldHandles = new List<IDisposable>();

            try
            {
                // Strip any existing Roblox singleton handles if a client was opened earlier
                CloseExistingRobloxSingletonHandles();

                // Pre-allocate local and global singleton objects
                TryAddMutex(heldHandles, "ROBLOX_singletonMutex");
                TryAddEvent(heldHandles, "ROBLOX_singletonEvent");
                TryAddMutex(heldHandles, @"Global\ROBLOX_singletonMutex");
                TryAddEvent(heldHandles, @"Global\ROBLOX_singletonEvent");

                App.Logger.WriteLine(LOG_IDENT, $"Acquired {heldHandles.Count} Roblox singleton lock handle(s)");

                try
                {
                    using var readyEvent = EventWaitHandle.OpenExisting(ReadyEventName);
                    readyEvent.Set();
                }
                catch
                {
                    // No waiter open
                }

                DateTime graceDeadline = DateTime.UtcNow.AddSeconds(25);
                int knownRobloxCount = 0;

                while (true)
                {
                    Thread.Sleep(1500);

                    var robloxProcs = Utilities.GetProcessesSafe()
                        .Where(p => p.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    if (robloxProcs.Count > 0)
                    {
                        if (robloxProcs.Count != knownRobloxCount)
                        {
                            knownRobloxCount = robloxProcs.Count;
                            CloseExistingRobloxSingletonHandles();
                        }

                        graceDeadline = DateTime.UtcNow.AddSeconds(8);
                        continue;
                    }

                    knownRobloxCount = 0;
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
                foreach (var h in heldHandles)
                {
                    try
                    {
                        if (h is Mutex m) m.ReleaseMutex();
                    }
                    catch { }
                    try { h.Dispose(); } catch { }
                }
            }
        }

        private static void TryAddMutex(List<IDisposable> list, string name)
        {
            try
            {
                list.Add(new Mutex(true, name, out _));
            }
            catch
            {
                // Ignore Global\ permission errors on restricted sessions
            }
        }

        private static void TryAddEvent(List<IDisposable> list, string name)
        {
            try
            {
                list.Add(new EventWaitHandle(false, EventResetMode.ManualReset, name));
            }
            catch
            {
                // Ignore Global\ permission errors on restricted sessions
            }
        }

        public static int CloseExistingRobloxSingletonHandles()
        {
            const string LOG_IDENT = "MultiInstanceManager::CloseSingletonHandles";
            int closedCount = 0;

            var pids = Utilities.GetProcessesSafe()
                .Where(p => p.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase))
                .Select(p => (ushort)p.Id)
                .ToHashSet();

            if (pids.Count == 0)
                return 0;

            IntPtr buffer = IntPtr.Zero;
            int bufferSize = 0x10000;

            try
            {
                while (true)
                {
                    buffer = Marshal.AllocHGlobal(bufferSize);
                    uint status = NtQuerySystemInformation(SystemHandleInformation, buffer, bufferSize, out int needed);
                    if (status == STATUS_INFO_LENGTH_MISMATCH)
                    {
                        Marshal.FreeHGlobal(buffer);
                        buffer = IntPtr.Zero;
                        bufferSize = Math.Max(bufferSize * 2, needed + 0x10000);
                        continue;
                    }
                    if (status != 0)
                        return 0;
                    break;
                }

                long handleCount = IntPtr.Size == 8 ? Marshal.ReadInt64(buffer) : Marshal.ReadInt32(buffer);
                IntPtr entryPtr = IntPtr.Add(buffer, IntPtr.Size);
                int entrySize = Marshal.SizeOf<SYSTEM_HANDLE_TABLE_ENTRY_INFO>();
                IntPtr currentProc = GetCurrentProcess();

                var procHandles = new Dictionary<ushort, IntPtr>();
                try
                {
                    foreach (ushort pid in pids)
                    {
                        IntPtr hProc = OpenProcess(PROCESS_DUP_HANDLE, false, pid);
                        if (hProc != IntPtr.Zero)
                            procHandles[pid] = hProc;
                    }

                    for (long i = 0; i < handleCount; i++)
                    {
                        var entry = Marshal.PtrToStructure<SYSTEM_HANDLE_TABLE_ENTRY_INFO>(entryPtr);
                        entryPtr = IntPtr.Add(entryPtr, entrySize);

                        if (!procHandles.TryGetValue(entry.UniqueProcessId, out IntPtr hTargetProc))
                            continue;

                        if (!DuplicateHandle(hTargetProc, (IntPtr)entry.HandleValue, currentProc, out IntPtr dupHandle, 0, false, DUPLICATE_SAME_ACCESS))
                            continue;

                        try
                        {
                            if (GetFileType(dupHandle) == FILE_TYPE_PIPE)
                                continue;

                            string? typeName = QueryObjectString(dupHandle, ObjectTypeInformation);
                            if (typeName != "Event" && typeName != "Mutant")
                                continue;

                            string? objName = QueryObjectString(dupHandle, ObjectNameInformation);
                            if (string.IsNullOrEmpty(objName))
                                continue;

                            if (objName.EndsWith("ROBLOX_singletonEvent", StringComparison.OrdinalIgnoreCase) ||
                                objName.EndsWith("ROBLOX_singletonMutex", StringComparison.OrdinalIgnoreCase))
                            {
                                if (DuplicateHandle(hTargetProc, (IntPtr)entry.HandleValue, IntPtr.Zero, out _, 0, false, DUPLICATE_CLOSE_SOURCE))
                                {
                                    closedCount++;
                                    App.Logger.WriteLine(LOG_IDENT, $"Closed {typeName} '{objName}' in Roblox PID {entry.UniqueProcessId}");
                                }
                            }
                        }
                        finally
                        {
                            CloseHandle(dupHandle);
                        }
                    }
                }
                finally
                {
                    foreach (var h in procHandles.Values)
                        CloseHandle(h);
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
            }
            finally
            {
                if (buffer != IntPtr.Zero)
                    Marshal.FreeHGlobal(buffer);
            }

            return closedCount;
        }

        private static string? QueryObjectString(IntPtr handle, int infoClass)
        {
            int size = 1024;
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                uint status = NtQueryObject(handle, infoClass, ptr, size, out _);
                if (status != 0)
                    return null;

                ushort length = (ushort)Marshal.ReadInt16(ptr);
                if (length == 0)
                    return null;

                IntPtr strPtr = Marshal.ReadIntPtr(ptr, IntPtr.Size);
                if (strPtr == IntPtr.Zero)
                    return null;

                return Marshal.PtrToStringUni(strPtr, length / 2);
            }
            catch
            {
                return null;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
    }
}
