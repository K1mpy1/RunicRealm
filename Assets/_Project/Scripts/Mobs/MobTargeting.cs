namespace RunicRealm
{
    /// <summary>Which mobs a rune picks among those within its range (Mob.Find).</summary>
    public enum MobTargeting
    {
        Nearest,
        Random,
        Strongest, // the most HP left: against giants and bosses
    }
}
