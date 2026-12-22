using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

// A namespace of your own: the game's types are global (Utils, Settings...), and a type of yours with the same name
// would be confused with the game's in error reports.

namespace JG.BabySteps
{
    // Changes tax increase and decrease amounts to allow smaller gradiations of taxes.
    // vesion 0.1,   changes default step to 0.1 from default 1 to allow
    // Build: dotnet build (see README.md), then copy the DLL into a mod folder.
    public class BabyStepsMod: SGCodeMod
    {
        public static BabyStepsMod Instance;

        public override void OnLoad()
        {
            Instance = this;
            Harmony.PatchAll(typeof(BabyStepsMod).Assembly);
        }
    }

    [HarmonyPatch]
    static class TaxPatches
    {
        static float GetTaxIncrement()
        {
            bool shiftPressed =
                Input.GetKey(KeyCode.LeftShift) ||
                Input.GetKey(KeyCode.RightShift);

            return shiftPressed ? 1f : 0.1f;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BudgetEstate), nameof(BudgetEstate.RaiseTax))]
        static bool RaiseTax(BudgetEstate __instance)
        {
            return AdjustTax(__instance, true);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BudgetEstate), nameof(BudgetEstate.LowerTax))]
        static bool LowerTax(BudgetEstate __instance)
        {
            return AdjustTax(__instance, false);
        }

        static bool AdjustTax(BudgetEstate __instance, bool raise)
        {
            try
            {
                float increment = GetTaxIncrement();
                float resolution = 1f / increment;

                // get current tax rate
                float current = World._.estateManager
                    .estates[(uint)__instance.estateType].taxRate;

                // scale for current resolution
                float scaled = current * resolution;

                // increment directionally
                float nextStep = raise 
                    ? Mathf.Floor(scaled) + 1f
                    : Mathf.Ceil(scaled) - 1f;

                // restore to fractional
                float next = nextStep / resolution;

                // Use the game's original setter.
                AccessTools.Method(typeof(BudgetEstate), "SetTax")
                    .Invoke(__instance, new object[] { next });

                return false; // Skip the original tax adjustment.
            }
            catch (Exception ex)
            {
                BabyStepsMod.Instance.LogError(ex.ToString());
                return true; // Fall back to the original behavior.
            }
        }
    }
}
