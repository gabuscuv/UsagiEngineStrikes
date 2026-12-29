using System;
using System.Collections.Generic;

namespace _4thof4th
{
    /// <summary>
    /// Raw BIOS record extracted by a host hardware-info adapter. Values remain
    /// strings so missing/malformed data is normalized by the shared mapper.
    /// </summary>
    public sealed class SystemInfoBiosRecord
    {
        public string Version { get; set; }
        public string Manufacturer { get; set; }
        public string ReleaseDate { get; set; }
    }

    /// <summary>
    /// Raw processor record extracted by a host hardware-info adapter.
    /// </summary>
    public sealed class SystemInfoProcessorRecord
    {
        public string DeviceId { get; set; }
        public string Name { get; set; }
        public string NumberOfCores { get; set; }
        public string MaxClockSpeedMHz { get; set; }
    }

    /// <summary>
    /// Raw computer-system record extracted by a host hardware-info adapter.
    /// </summary>
    public sealed class SystemInfoComputerSystemRecord
    {
        public string Manufacturer { get; set; }
        public string Model { get; set; }
    }

    /// <summary>
    /// Pure, presentation-independent mapping from raw hardware records to the
    /// validated intro DTO. Multiple devices are resolved by ordinal minimum key
    /// so results do not depend on enumeration order.
    /// </summary>
    public static class SystemInfoHardwareMapper
    {
        public static SystemInfoSnapshot Map(
            IEnumerable<SystemInfoBiosRecord> biosRecords,
            IEnumerable<SystemInfoProcessorRecord> processorRecords,
            IEnumerable<SystemInfoComputerSystemRecord> computerSystemRecords,
            string totalMemoryBytes)
        {
            string biosVersion = null;
            string biosManufacturer = null;
            string biosReleaseDate = null;
            SelectOrdinalMinimum(
                biosRecords,
                delegate(SystemInfoBiosRecord record)
                {
                    return (record.Version ?? "") + "\0" +
                        (record.Manufacturer ?? "") + "\0" +
                        (record.ReleaseDate ?? "");
                },
                delegate(SystemInfoBiosRecord record)
                {
                    biosVersion = record.Version;
                    biosManufacturer = record.Manufacturer;
                    biosReleaseDate = record.ReleaseDate;
                });

            string processorName = null;
            string processorCores = null;
            string processorMaxClock = null;
            SelectOrdinalMinimum(
                processorRecords,
                delegate(SystemInfoProcessorRecord record)
                {
                    return (record.DeviceId ?? "") + "\0" + (record.Name ?? "");
                },
                delegate(SystemInfoProcessorRecord record)
                {
                    processorName = record.Name;
                    processorCores = record.NumberOfCores;
                    processorMaxClock = record.MaxClockSpeedMHz;
                });

            string systemManufacturer = null;
            string systemModel = null;
            SelectOrdinalMinimum(
                computerSystemRecords,
                delegate(SystemInfoComputerSystemRecord record)
                {
                    return (record.Manufacturer ?? "") + "\0" + (record.Model ?? "");
                },
                delegate(SystemInfoComputerSystemRecord record)
                {
                    systemManufacturer = record.Manufacturer;
                    systemModel = record.Model;
                });

            return new SystemInfoSnapshot(
                biosVersion,
                biosManufacturer,
                biosReleaseDate,
                processorName,
                SystemInfoValueParser.ParseNonNegativeInt(processorCores),
                SystemInfoValueParser.ParseNonNegativeInt(processorMaxClock),
                SystemInfoValueParser.ParseNonNegativeLong(totalMemoryBytes),
                systemManufacturer,
                systemModel);
        }

        private static void SelectOrdinalMinimum<T>(
            IEnumerable<T> records,
            Func<T, string> keySelector,
            Action<T> apply) where T : class
        {
            if (records == null) return;

            string selectedKey = null;
            foreach (T record in records)
            {
                if (record == null) continue;
                string key = keySelector(record);
                if (selectedKey == null || string.CompareOrdinal(key, selectedKey) < 0)
                {
                    selectedKey = key;
                    apply(record);
                }
            }
        }
    }
}
