namespace FlydoUpgrades
{
    // Assets and game data that differ between DLC combinations.
    internal static class FlydoContent
    {
        // Flydos are robots; the radbolt Flydo follows the research that unlocks radbolt storage.
        public const string RobotTech = "ArtificialFriends";
        public const string RadboltTech = "NuclearStorage";

        public static bool Bionic => DlcManager.IsContentSubscribed(Dlc.Bionic);

        // Tints are unreadable on the blue vanilla Flydo, so every Flydo of this mod wears the white skin.
        public static KAnimFile Anim => Assets.GetAnim("flydoupgrades_drone_kanim");

        // The Flydo's own loop ships with the Bionic Booster Pack; the Shine Bug loop is in the base game.
        public static string FlyingLoop => GlobalAssets.GetSound("Flydo_flying_LP") ?? GlobalAssets.GetSound("ShineBug_wings_LP");

        public static string TechFor(FlydoBase flydoBase) => flydoBase == FlydoBase.Radbolt ? RadboltTech : RobotTech;

        public static string ResearchLine(FlydoBase flydoBase) =>
            string.Format(ModStrings.Get("STRINGS.FLYDOUPGRADES.CODEX.RESEARCH"), Strings.Get("STRINGS.RESEARCH.TECHS." + TechFor(flydoBase).ToUpperInvariant() + ".NAME").String);
    }
}
