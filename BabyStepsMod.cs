using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

// Changes tax increase and decrease amounts to allow smaller gradiations of taxes.
// versions
//    v0.1   changes default step to 0.1 from default 1 to allow
//    v0.2   holding shift while moves to next light lower full percent
//    v0.3   allows landTax to be moved by 0.01 vs default 0.10,
//           Shift now triggers default behavior for both taxRate and landTax
//    v0.4   Allow 0.05 and 0.01 adjustments at low tax rates.

namespace JG.BabySteps
{
    // Instance of Mod and Patch on Load    
    
    [Serializable]
    public class BabyStepsSettings
    {
        public bool AdaptiveTaxEnabled = true;

        public int TaxThresholdFine01 = 2;
        public int TaxThresholdFine05 = 6;
    }
    public class BabyStepsMod: SGCodeMod
    {
        public static BabyStepsMod Instance;
        public BabyStepsSettings settings = new BabyStepsSettings();

        public override void OnLoad()
        {
            Instance = this;
            Harmony.PatchAll(typeof(BabyStepsMod).Assembly);
        }
    }

    // Patches for Mod
    [HarmonyPatch]
    static class TaxPatches
    {
        static float TaxThresholdFine01 = 2f;
        static float TaxThresholdFine05 = 6f;

        static bool UseDefaultIncrement()
        {
            return Input.GetKey(KeyCode.LeftShift) ||
                   Input.GetKey(KeyCode.RightShift);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BudgetEstate), nameof(BudgetEstate.RaiseTax))]
        static bool RaiseTax(BudgetEstate __instance)
        {
            if (UseDefaultIncrement())
                return true;

            float current = World._.estateManager
                .estates[(uint)__instance.estateType].taxRate;

            float resolution = 10f;

            if (BabyStepsMod.Instance.settings.AdaptiveTaxEnabled)
            {
                resolution = current < BabyStepsMod.Instance.settings.TaxThresholdFine01 ? 100f :
                             current < BabyStepsMod.Instance.settings.TaxThresholdFine05 ? 20f : 10f;
            }

            float next = (Mathf.Floor(current * resolution + 0.0001f) + 1f)
                         / resolution;

            AccessTools.Method(typeof(BudgetEstate), "SetTax")
                .Invoke(__instance, new object[] { next });

            return false;
        }
      

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BudgetEstate), nameof(BudgetEstate.LowerTax))]
        static bool LowerTax(BudgetEstate __instance)
        {
            if (UseDefaultIncrement())
                return true;

            float current = World._.estateManager
                .estates[(uint)__instance.estateType].taxRate;

            float resolution = 10f;


            if (BabyStepsMod.Instance.settings.AdaptiveTaxEnabled)
            {
                resolution = current <= BabyStepsMod.Instance.settings.TaxThresholdFine01 ? 100f :
                             current <= BabyStepsMod.Instance.settings.TaxThresholdFine05 ? 20f : 10f;
            }

            float next = (Mathf.Ceil(current * resolution - 0.0001f) - 1f)
                         / resolution;

            AccessTools.Method(typeof(BudgetEstate), "SetTax")
                .Invoke(__instance, new object[] { next });

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Budget), nameof(Budget.ChangeLandTax))]
        static bool ChangeLandTax(ref float ___landTax, bool increase)
        {
            float increment = UseDefaultIncrement() ? 0.1f : 0.01f;
            float resolution = 1f / increment;

            float scaled = ___landTax * resolution;

            float nextStep = increase
                ? Mathf.Floor(scaled + 0.0001f) + 1f
                : Mathf.Ceil(scaled - 0.0001f) - 1f;

            ___landTax = Mathf.Clamp(
                nextStep / resolution,
                0f,
                1f
            );

            return false;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(BudgetEstate), nameof(BudgetEstate.UpdateTaxIncome))]
        static IEnumerable<CodeInstruction> UpdateTaxIncome(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldstr &&
                    instruction.operand is string format &&
                    format == "0.#")
                {
                    instruction.operand = "0.##";
                }

                yield return instruction;
            }
        }
    }
}
