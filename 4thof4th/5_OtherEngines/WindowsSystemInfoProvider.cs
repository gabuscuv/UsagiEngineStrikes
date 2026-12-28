using System;
using System.Management;

namespace _4thof4th
{
    /// <summary>
    /// Contained legacy Windows WMI provider. Queries are bounded by
    /// SystemInfoLoader's timeout at the boundary, and multiple devices are
    /// selected deterministically by ordinal identity.
    /// </summary>
    internal sealed class LegacyWmiSystemInfoProvider : ISystemInfoProvider
    {
        public SystemInfoSnapshot GetSystemInfo()
        {
            string biosVersion;
            string biosManufacturer;
            string biosReleaseDate;
            ReadBios(out biosVersion, out biosManufacturer, out biosReleaseDate);

            string processorName;
            string processorCores;
            string processorMaxClock;
            ReadProcessor(out processorName, out processorCores, out processorMaxClock);

            string totalMemory;
            string systemManufacturer;
            string systemModel;
            ReadComputerSystem(out totalMemory, out systemManufacturer, out systemModel);

            return new SystemInfoSnapshot(
                biosVersion,
                biosManufacturer,
                biosReleaseDate,
                processorName,
                SystemInfoValueParser.ParseNonNegativeInt(processorCores),
                SystemInfoValueParser.ParseNonNegativeInt(processorMaxClock),
                SystemInfoValueParser.ParseNonNegativeLong(totalMemory),
                systemManufacturer,
                systemModel);
        }

        private static void ReadBios(
            out string version,
            out string manufacturer,
            out string releaseDate)
        {
            version = null;
            manufacturer = null;
            releaseDate = null;
            string selectedKey = null;

            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                "SELECT Version, Manufacturer, ReleaseDate FROM Win32_BIOS"))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementObject obj in results)
                {
                    try
                    {
                        string candidateVersion = ReadProperty(obj, "Version");
                        string candidateManufacturer = ReadProperty(obj, "Manufacturer");
                        string candidateReleaseDate = ReadProperty(obj, "ReleaseDate");
                        string key = (candidateVersion ?? "") + "\0" +
                            (candidateManufacturer ?? "") + "\0" +
                            (candidateReleaseDate ?? "");
                        if (selectedKey == null || string.CompareOrdinal(key, selectedKey) < 0)
                        {
                            selectedKey = key;
                            version = candidateVersion;
                            manufacturer = candidateManufacturer;
                            releaseDate = candidateReleaseDate;
                        }
                    }
                    finally
                    {
                        obj.Dispose();
                    }
                }
            }
        }

        private static void ReadProcessor(
            out string name,
            out string cores,
            out string maxClockMHz)
        {
            name = null;
            cores = null;
            maxClockMHz = null;
            string selectedKey = null;

            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                "SELECT Name, NumberOfCores, MaxClockSpeed, DeviceID FROM Win32_Processor"))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementObject obj in results)
                {
                    try
                    {
                        string candidateName = ReadProperty(obj, "Name");
                        string candidateDeviceId = ReadProperty(obj, "DeviceID");
                        string key = (candidateDeviceId ?? "") + "\0" + (candidateName ?? "");
                        if (selectedKey == null || string.CompareOrdinal(key, selectedKey) < 0)
                        {
                            selectedKey = key;
                            name = candidateName;
                            cores = ReadProperty(obj, "NumberOfCores");
                            maxClockMHz = ReadProperty(obj, "MaxClockSpeed");
                        }
                    }
                    finally
                    {
                        obj.Dispose();
                    }
                }
            }
        }

        private static void ReadComputerSystem(
            out string totalMemory,
            out string manufacturer,
            out string model)
        {
            totalMemory = null;
            manufacturer = null;
            model = null;
            string selectedKey = null;

            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                "SELECT TotalPhysicalMemory, Manufacturer, Model FROM Win32_ComputerSystem"))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementObject obj in results)
                {
                    try
                    {
                        string candidateManufacturer = ReadProperty(obj, "Manufacturer");
                        string candidateModel = ReadProperty(obj, "Model");
                        string key = (candidateManufacturer ?? "") + "\0" + (candidateModel ?? "");
                        if (selectedKey == null || string.CompareOrdinal(key, selectedKey) < 0)
                        {
                            selectedKey = key;
                            totalMemory = ReadProperty(obj, "TotalPhysicalMemory");
                            manufacturer = candidateManufacturer;
                            model = candidateModel;
                        }
                    }
                    finally
                    {
                        obj.Dispose();
                    }
                }
            }
        }

        private static string ReadProperty(ManagementBaseObject obj, string propertyName)
        {
            try
            {
                object value = obj[propertyName];
                if (value == null) return null;
                return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (ManagementException)
            {
                return null;
            }
        }
    }
}
