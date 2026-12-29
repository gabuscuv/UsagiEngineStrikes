using System;
using System.Collections.Generic;
using System.Globalization;
using Hardware.Info;

namespace _4thof4th
{
    /// <summary>
    /// Shared Hardware.Info-backed provider for both hosts. Only the four
    /// refresh groups required by the intro are read, never a full refresh.
    /// Hardware.Info still uses WMI internally on Windows and native OS sources
    /// (/proc, /sys, /dev, sysctl/system_profiler) on other platforms.
    /// </summary>
    public sealed class HardwareInfoSystemInfoProvider : ISystemInfoProvider
    {
        public SystemInfoSnapshot GetSystemInfo()
        {
            HardwareInfo info = new HardwareInfo();
            info.RefreshBIOSList();
            info.RefreshCPUList(false, 0, false);
            info.RefreshComputerSystemList();
            info.RefreshMemoryStatus();

            List<SystemInfoBiosRecord> biosRecords = new List<SystemInfoBiosRecord>();
            if (info.BiosList != null)
            {
                for (int i = 0; i < info.BiosList.Count; i++)
                {
                    BIOS bios = info.BiosList[i];
                    if (bios == null) continue;
                    biosRecords.Add(new SystemInfoBiosRecord
                    {
                        Version = bios.Version,
                        Manufacturer = bios.Manufacturer,
                        ReleaseDate = bios.ReleaseDate
                    });
                }
            }

            List<SystemInfoProcessorRecord> processorRecords = new List<SystemInfoProcessorRecord>();
            if (info.CpuList != null)
            {
                for (int i = 0; i < info.CpuList.Count; i++)
                {
                    CPU cpu = info.CpuList[i];
                    if (cpu == null) continue;
                    string deviceId = JoinIdentity(cpu.SocketDesignation, cpu.ProcessorId);
                    processorRecords.Add(new SystemInfoProcessorRecord
                    {
                        DeviceId = deviceId,
                        Name = cpu.Name,
                        NumberOfCores = cpu.NumberOfCores.ToString(CultureInfo.InvariantCulture),
                        MaxClockSpeedMHz = cpu.MaxClockSpeed.ToString(CultureInfo.InvariantCulture)
                    });
                }
            }

            List<SystemInfoComputerSystemRecord> computerSystemRecords =
                new List<SystemInfoComputerSystemRecord>();
            if (info.ComputerSystemList != null)
            {
                for (int i = 0; i < info.ComputerSystemList.Count; i++)
                {
                    ComputerSystem system = info.ComputerSystemList[i];
                    if (system == null) continue;
                    computerSystemRecords.Add(new SystemInfoComputerSystemRecord
                    {
                        Manufacturer = system.Vendor,
                        Model = system.Name
                    });
                }
            }

            string totalMemoryBytes = null;
            MemoryStatus memoryStatus = info.MemoryStatus;
            if (memoryStatus != null)
            {
                totalMemoryBytes = memoryStatus.TotalPhysical.ToString(CultureInfo.InvariantCulture);
            }

            return SystemInfoHardwareMapper.Map(
                biosRecords,
                processorRecords,
                computerSystemRecords,
                totalMemoryBytes);
        }

        private static string JoinIdentity(string socketDesignation, string processorId)
        {
            if (string.IsNullOrEmpty(socketDesignation)) return processorId;
            if (string.IsNullOrEmpty(processorId)) return socketDesignation;
            return socketDesignation + "\0" + processorId;
        }
    }
}
