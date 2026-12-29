using System;
using _4thof4th;

namespace PlatformAdapterSmoke
{
    internal static class Program
    {
        private static int Main()
        {
            SystemInfoLoadResult result = SystemInfoLoader.LoadWithTimeout(
                new HardwareInfoSystemInfoProvider(),
                SystemInfoLoader.DefaultTimeoutMilliseconds);
            if (!result.Succeeded)
            {
                Console.Error.WriteLine("Hardware.Info provider failed: " + result.Diagnostic);
                return 1;
            }

            SystemInfoSnapshot info = result.Info;
            Console.WriteLine(
                "Hardware.Info snapshot: CPU=" + info.ProcessorName +
                ", cores=" + info.ProcessorCores +
                ", clockMHz=" + info.ProcessorMaxClockMHz +
                ", memoryBytes=" + info.TotalMemoryBytes +
                ", model=" + info.SystemModel);

            if (info.TotalMemoryBytes <= 0)
            {
                Console.Error.WriteLine("Hardware.Info provider returned no physical memory.");
                return 1;
            }
            return 0;
        }
    }
}
