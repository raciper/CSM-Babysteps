using HarmonyLib;
using UnityEngine;

// Changes tax increase and decrease amounts to allow smaller gradiations of taxes.
// versions
//    v0.1   changes default step to 0.1 from default 1 to allow
//    v0.2   holding shift while moves to next light lower full percent
//    v0.3   allows landTax to be moved by 0.01 vs default 0.10,
//           Shift now triggers default behavior for both taxRate and landTax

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

            float next = (Mathf.Floor(current * 10f + 0.0001f) + 1f) / 10f;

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

            float next = (Mathf.Ceil(current * 10f - 0.0001f) - 1f) / 10f;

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
    }
}
