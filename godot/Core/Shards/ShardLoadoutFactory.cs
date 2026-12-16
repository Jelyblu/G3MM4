namespace G3MM4.Shards
{
    public static class ShardLoadoutFactory
    {
        /// <summary>An empty loadout with the config's RAM and rarity costs.</summary>
        public static ShardLoadout CreateLoadout(this IShardLoadoutConfig config) =>
            new ShardLoadout(config.RamCapacity, config.CommonCost, config.RareCost, config.EpicCost);
    }
}
