using System;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Result of planning a unit training order: final cost, time, stock consumed or validation error.</summary>
    public struct UnitTrainPlan
    {
        /// <summary>Gold charged when the unit is queued.</summary>
        public int Gold;

        /// <summary>Wood charged when the unit is queued.</summary>
        public int Wood;

        /// <summary>Food charged when the unit is queued.</summary>
        public int Food;

        /// <summary>Training time in seconds.</summary>
        public float Seconds;

        /// <summary>Localization key of the validation error, or empty when the plan is valid.</summary>
        public string ErrorKey;

        /// <summary>Salvaged loot pieces consumed when this unit is queued.</summary>
        public string[] StockPieces;

        /// <summary>True when the plan passed every validation rule.</summary>
        public bool IsValid => string.IsNullOrEmpty(ErrorKey);

        /// <summary>Creates an invalid plan carrying an alert key.</summary>
        /// <param name="errorKey">Localization key describing why the loadout is rejected.</param>
        /// <returns>An invalid plan.</returns>
        public static UnitTrainPlan Invalid(string errorKey) => new UnitTrainPlan
        {
            ErrorKey = errorKey,
            StockPieces = Array.Empty<string>()
        };
    }
}