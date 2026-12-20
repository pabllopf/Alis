namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Status storage helpers shared by units and abilities (kept on the unit itself).</summary>
    public static class StatusQueries
    {
        /// <summary>True when the unit has at least one active status of the given kind.</summary>
        public static bool Has(Unit unit, StatusKind kind)
        {
            if (unit?.Statuses == null)
            {
                return false;
            }

            for (int i = 0; i < unit.Statuses.Count; i++)
            {
                if (unit.Statuses[i].Kind == kind && unit.Statuses[i].TimeLeft > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets the strongest magnitude of a status kind on the unit.</summary>
        public static bool TryGetMagnitude(Unit unit, StatusKind kind, out float magnitude)
        {
            magnitude = 0f;
            if (unit?.Statuses == null)
            {
                return false;
            }

            bool found = false;
            for (int i = 0; i < unit.Statuses.Count; i++)
            {
                StatusEffect status = unit.Statuses[i];
                if (status.Kind == kind && status.TimeLeft > 0f && (!found || status.Magnitude > magnitude))
                {
                    magnitude = status.Magnitude;
                    found = true;
                }
            }

            return found;
        }
    }
}