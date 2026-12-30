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
//           Shift now triggers default behavior for both taxRate 
//           Shift snaps landTax to 0.10 increments
//    v0.4   Allow 0.01 adjustments below 10% and alt is held

namespace JG.BabySteps
{
    // Instance of Mod and Patch on Load    
    
    public class BabyStepsMod: SGCodeMod
    {
        public static BabyStepsMod Instance;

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
        const float BabyStep = 10f;            // for 0.1% Tax Rate Resolution
        const float FineStep = 100f;           // for 0.01% Tax Rate Resolution
        const float DefaultLandTaxStep = 10f;  // for $0.10 Land Tax Resolution
        const float ModLandTaxStep = 100f;     // for $0.01 Land Tax Resolution
        const float Epsilon = 0.0001f;         // tolerance for float precision

        static bool UseDefaultIncrement()
        {
            return Input.GetKey(KeyCode.LeftShift) ||
                   Input.GetKey(KeyCode.RightShift);
        }

        static bool UseFineIncrement()
        {
            return Input.GetKey(KeyCode.LeftAlt) ||
                   Input.GetKey(KeyCode.RightAlt);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BudgetEstate), nameof(BudgetEstate.RaiseTax))]
        static bool RaiseTax(BudgetEstate __instance)
        {
            if (UseDefaultIncrement())
                return true;

            float current = World._.estateManager
                .estates[(uint)__instance.estateType].taxRate;

            bool useFine = current < 10f && UseFineIncrement();  // avoid 4 digit display

            float resolution = useFine ? FineStep : BabyStep;
                
            float next = (Mathf.Floor(current * resolution + Epsilon) + 1f)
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

            bool useFine = current <= 10f && UseFineIncrement();  // avoid 4 digit display

            float resolution = useFine ? FineStep : BabyStep;

            float next = (Mathf.Ceil(current * resolution - Epsilon) - 1f)
                         / resolution;

            AccessTools.Method(typeof(BudgetEstate), "SetTax")
                .Invoke(__instance, new object[] { next });

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Budget), nameof(Budget.ChangeLandTax))]
        static bool ChangeLandTax(ref float ___landTax, bool increase)
        {
            float resolution = UseDefaultIncrement() ? DefaultLandTaxStep : ModLandTaxStep;

            float scaled = ___landTax * resolution;

            float nextStep = increase
                ? Mathf.Floor(scaled + Epsilon) + 1f
                : Mathf.Ceil(scaled - Epsilon) - 1f;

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
