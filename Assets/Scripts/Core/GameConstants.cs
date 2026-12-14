namespace FinalProject.Core
{
    public static class GameConstants
    {
        public const int MaxPlayers = 4;
        public const int TeamSize = 2;
        public const int NetworkTickRate = 30;
        public const float NetworkTickDelta = 1f / NetworkTickRate;

        public const float RoundDurationSeconds = 300f;
        public const int CapturesToWin = 3;
        public const float CountdownSeconds = 3f;

        public const float PlayerSpeed = 6f;
        public const float FlagCarrierSpeedMultiplier = 0.9f;

        public const float StunChestHeight = 0.9f;
        public const float StunHitRadius = 0.2f;

        public const int MaxBufferedInputs = 60;
        public const int MaxCatchUpPerTick = 6;
        public const float ReconciliationThreshold = 0.25f;
        public const float ReconciliationSnapThreshold = 2.5f;
        public const float ReconciliationSmoothSeconds = 0.1f;
        public const float RemoteSmoothSeconds = 0.08f;
        public const float AuthoritativeTeleportThreshold = 3f;

        public const float StunRange = 8f;
        public const float StunDurationSeconds = 1.8f;
        public const float StunCooldownSeconds = 2.5f;
        public const float StunOriginTolerance = 1f;

        public const float FlagPickupRadius = 1.5f;
        public const float FlagDropLockoutSeconds = 0.75f;
        public const float FlagReturnSeconds = 15f;
    }
}
