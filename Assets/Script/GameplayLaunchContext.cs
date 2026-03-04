using System;

namespace ScooterGame
{
    /// <summary>
    /// Persists lightweight launch data between the menu and gameplay scene without relying on DontDestroyOnLoad objects.
    /// </summary>
    public static class GameplayLaunchContext
    {
        private const int FallbackSeed = 13745731;
        private static readonly System.Random SeedGenerator = new System.Random();

        /// <summary>
        /// Identifies which flavour of gameplay should be initialised.
        /// </summary>
        public static GameplayMode Mode { get; private set; } = GameplayMode.Practice;

        /// <summary>
        /// Seed shared across systems (traffic, level chunks, power-ups) for reproducibility.
        /// </summary>
        public static int Seed { get; private set; } = FallbackSeed;

        /// <summary>
        /// True after the menu configured a launch and until the gameplay scene consumes it.
        /// </summary>
        public static bool HasPendingLaunch { get; private set; }

        /// <summary>
        /// Configure an online match. A seed can be provided by the networking layer, otherwise one will be generated.
        /// </summary>
        public static void ConfigureOnlineMatch(int? seed = null)
        {
            Mode = GameplayMode.Online;
            Seed = seed ?? GenerateSeed();
            HasPendingLaunch = true;
        }

        /// <summary>
        /// Configure a local practice run. Generates a fresh seed unless an override is provided.
        /// </summary>
        public static void ConfigurePracticeRun(int? seed = null)
        {
            Mode = GameplayMode.Practice;
            Seed = seed ?? GenerateSeed();
            HasPendingLaunch = true;
        }

        /// <summary>
        /// Called by the gameplay scene once it has consumed the context.
        /// </summary>
        public static void ClearPendingLaunch()
        {
            HasPendingLaunch = false;
        }

        /// <summary>
        /// Returns the current seed while ensuring a non-zero value is available even if the menu never configured a launch.
        /// </summary>
        public static int GetSeedOrGenerate()
        {
            if (!HasPendingLaunch && Seed == FallbackSeed)
            {
                Seed = GenerateSeed();
            }

            return Seed;
        }

        private static int GenerateSeed()
        {
            var buffer = new byte[4];
            SeedGenerator.NextBytes(buffer);
            return BitConverter.ToInt32(buffer, 0);
        }
    }

    /// <summary>
    /// Gameplay modes supported by the project.
    /// </summary>
    public enum GameplayMode
    {
        Practice,
        Online
    }
}
