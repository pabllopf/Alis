namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Parses status identifiers used in data files.</summary>
    public static class StatusRules
    {
        /// <summary>Maps a data string to a status kind.</summary>
        /// <param name="id">Status id (poison, burn, blindness, slow, armorBreak, damageBuff, regen).</param>
        /// <param name="kind">Receives the parsed kind.</param>
        /// <returns>True when the id is valid.</returns>
        public static bool TryParseStatus(string id, out StatusKind kind)
        {
            switch (id)
            {
                case "poison": kind = StatusKind.Poison; return true;
                case "burn": kind = StatusKind.Burn; return true;
                case "blindness": kind = StatusKind.Blindness; return true;
                case "slow": kind = StatusKind.Slow; return true;
                case "armorBreak": kind = StatusKind.ArmorBreak; return true;
                case "damageBuff": kind = StatusKind.DamageBuff; return true;
                case "regen": kind = StatusKind.Regen; return true;
                default: kind = StatusKind.Poison; return false;
            }
        }
    }
}