using System;
using System.Collections.Generic;

namespace CharacterizationTests
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            List<KeyValuePair<string, Action>> tests = new List<KeyValuePair<string, Action>>();
            MapDataTests.Register(tests);
            BinaryMapTests.Register(tests);
            SceneMapLoadingTests.Register(tests);
            SceneLoaderTests.Register(tests);
            DialogueTests.Register(tests);
            CollisionTests.Register(tests);
            PlatformTests.Register(tests);
            BattleUpdateTests.Register(tests);
            LifecycleTests.Register(tests);
            IntroTests.Register(tests);
            GeometryTests.Register(tests);
            PlayerProjectileTests.Register(tests);
            UtilityGradientTests.Register(tests);
            FeatureSupportTests.Register(tests);
            ContentManifestTests.Register(tests);
            AudioContractTests.Register(tests);
            AudioPlaybackTests.Register(tests);
            FmPlaybackTests.Register(tests);
            EditorSessionTests.Register(tests);
            EditorToolingTests.Register(tests);
            EditorRuntimeDebugTests.Register(tests);

            int passed = 0;
            int failed = 0;

            foreach (KeyValuePair<string, Action> test in tests)
            {
                if (args.Length > 0 && test.Key.IndexOf(args[0], StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                TestEnvironment.Reset();
                try
                {
                    test.Value();
                    passed++;
                    Console.WriteLine("PASS " + test.Key);
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine("FAIL " + test.Key);
                    Console.WriteLine("     " + ex.GetType().Name + ": " + ex.Message);
                    Console.WriteLine(ex.StackTrace);
                }
            }

            Console.WriteLine();
            Console.WriteLine("Tests run: " + (passed + failed) + ", passed: " + passed + ", failed: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
