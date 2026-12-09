namespace FlydoUpgrades
{
    // Assets and game data that differ between DLC combinations.
    internal static class FlydoContent
    {
        // Flydos are robots; the radbolt Flydo follows the research that unlocks radbolt storage.
        public const string RobotTech = "ArtificialFriends";
        public const string RadboltTech = "NuclearStorage";

        public static bool Bionic => DlcManager.IsContentSubscribed(Dlc.Bionic);

        public static KAnimFile Anim => Assets.GetAnim(Bionic ? "swoopy_bot_kanim" : "flydoupgrades_drone_kanim");

        // The Flydo's own loop ships with the Bionic Booster Pack; the Shine Bug loop is in the base game.
        public static string FlyingLoop => GlobalAssets.GetSound("Flydo_flying_LP") ?? GlobalAssets.GetSound("ShineBug_wings_LP");

        public static string TechFor(FlydoBase flydoBase) => flydoBase == FlydoBase.Radbolt ? RadboltTech : RobotTech;
    }
}
