using System.Runtime.InteropServices;

namespace Bloxstrap.Utility
{
    public static class HardwareMonitorInfo
    {
        private const int ENUM_CURRENT_SETTINGS = -1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool EnumDisplaySettings(string? lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        public record SystemHardwareSnapshot(
            int Width,
            int Height,
            int RefreshRateHz,
            double TotalRamGb,
            int CpuThreads,
            GpuOptimizer.GpuInfo GpuInfo);

        public static SystemHardwareSnapshot GetSnapshot()
        {
            int width = 1920;
            int height = 1080;
            int hz = 60;

            try
            {
                var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
                if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm))
                {
                    if (dm.dmPelsWidth > 0) width = dm.dmPelsWidth;
                    if (dm.dmPelsHeight > 0) height = dm.dmPelsHeight;
                    if (dm.dmDisplayFrequency > 1) hz = dm.dmDisplayFrequency;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HardwareMonitorInfo::GetSnapshot(Display)", ex);
            }

            double ramGb = 0;
            try
            {
                var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
                if (GlobalMemoryStatusEx(ref mem))
                    ramGb = Math.Round(mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0), 1);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HardwareMonitorInfo::GetSnapshot(RAM)", ex);
            }

            return new SystemHardwareSnapshot(
                width,
                height,
                hz,
                ramGb,
                Environment.ProcessorCount,
                GpuOptimizer.DetectGpus());
        }
    }
}
