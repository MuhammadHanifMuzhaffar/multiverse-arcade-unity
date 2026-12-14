namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Sinyal event umpan balik gameplay untuk kamera, VFX, dan audio pada tahap selanjutnya.
    /// </summary>
    public enum ImpactFeedbackKind
    {
        LaneSwitch = 0,
        BeaconCollected = 1,
        NearMiss = 2,
        OverdriveDash = 3,
        ShieldCollected = 4,
        ShieldAbsorbed = 5,
        CrateLanded = 6,
        FatalCrash = 7,
        ClearSurgeStart = 8,
        ClearSurgeEnd = 9
    }
}
