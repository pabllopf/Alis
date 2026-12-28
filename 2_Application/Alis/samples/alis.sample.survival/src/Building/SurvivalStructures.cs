// --------------------------------------------------------------------------
//  File:SurvivalStructures.cs
//  Alis: WILDERNESS - The Last Survivor - runtime structure entities and station jobs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Survival
{
    /// <summary>Runtime placed structure with state, optional storage and processing job.</summary>
    public sealed class StructureEntity
    {
        /// <summary>Gets or sets unique runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets structure kind.</summary>
        public StructureKind Kind { get; set; }

        /// <summary>Gets or sets center world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets rotation quarter turns (0..3).</summary>
        public int Rotation { get; set; }

        /// <summary>Gets or sets whether campfire/torch is lit.</summary>
        public bool Lit { get; set; }

        /// <summary>Gets or sets whether door is open.</summary>
        public bool Open { get; set; }

        /// <summary>Gets or sets animation clock.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets hit/interaction flash timer.</summary>
        public float HitFlashTimer { get; set; }

        /// <summary>Gets or sets active station recipe id, or empty.</summary>
        public string JobRecipeId { get; set; } = string.Empty;

        /// <summary>Gets or sets station job remaining seconds.</summary>
        public float JobTimer { get; set; }

        /// <summary>Gets or sets station job total seconds.</summary>
        public float JobTotal { get; set; }

        /// <summary>Gets or sets station result item id.</summary>
        public string JobResultItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets station result count.</summary>
        public int JobResultCount { get; set; }

        /// <summary>Gets or sets spike trap cooldown timer.</summary>
        public float TrapCooldown { get; set; }

        /// <summary>Gets chest storage (null for non-chests).</summary>
        public SurvivalInventory Storage { get; private set; }

        /// <summary>Gets definition.</summary>
        public StructureDef Def => StructureCatalog.Get(Kind);

        /// <summary>Gets whether a station job is in progress.</summary>
        public bool HasActiveJob => !string.IsNullOrEmpty(JobRecipeId) && JobTimer > 0f;

        /// <summary>Gets job progress in [0, 1].</summary>
        public float JobProgress => JobTotal <= 0f ? 0f : 1f - JobTimer / JobTotal;

        /// <summary>Gets whether the structure blocks movement right now.</summary>
        public bool IsSolidNow => Def.IsSolid && !(Kind == StructureKind.WoodenDoor && Open);

        /// <summary>Gets whether the structure emits light right now.</summary>
        public bool IsLitLight => Def.LightRadius > 0f && Lit;

        /// <summary>Ensures a storage inventory exists when the structure is a chest.</summary>
        public void EnsureStorage()
        {
            if (Def.IsStorage && Storage == null)
            {
                Storage = new SurvivalInventory(Def.StorageSlots > 0 ? Def.StorageSlots : SurvivalConfig.ChestSlots);
            }
        }

        /// <summary>Starts a station job with already-consumed ingredients.</summary>
        /// <param name="recipe">Recipe being processed.</param>
        public void StartJob(RecipeDef recipe)
        {
            if (recipe == null)
            {
                return;
            }

            JobRecipeId = recipe.Id;
            JobResultItemId = recipe.ResultItemId;
            JobResultCount = recipe.ResultCount;
            JobTimer = recipe.CraftSeconds;
            JobTotal = recipe.CraftSeconds;
        }

        /// <summary>Clears the active job.</summary>
        public void ClearJob()
        {
            JobRecipeId = string.Empty;
            JobResultItemId = string.Empty;
            JobResultCount = 0;
            JobTimer = 0f;
            JobTotal = 0f;
        }
    }
}
