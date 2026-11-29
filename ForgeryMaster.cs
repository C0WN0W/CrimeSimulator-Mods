using BepInEx;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection.Emit;
using Micosmo.SensorToolkit;
using Fusion;
using UnityEngine;

namespace ForgeryMaster
{
    [BepInPlugin("com.cownow.cs.forgery", "Forgery Master", "1.0.0")]
    public class ForgeryMaster : BaseUnityPlugin
    {
        private void Awake()
        {
            var harmony = new Harmony("com.cownow.cs.forgery");
            harmony.PatchAll();

            Logger.LogInfo("Forgery Master Loaded!");
        }
    }
    
    public class main
    {
        [HarmonyPatch(typeof(ForgeryWorkshop), "LoadWorkshop")]
        public class InfinityUse
        {
            public static void Postfix(ForgeryWorkshop __instance)
            {
                __instance.usedOnQuota = -1;
            }
        }

        // Has effect, but i plan to rewrite this function so no longer use thus below
        //
        //[HarmonyPatch(typeof(ForgeryWorkshop), "DuplicateItem")]
        //public class PerfectDuplicate
        //{
        //    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        //    {
        //        var codes = new List<CodeInstruction>(instructions);
        //        int patch1Idx = -1;
        //        int patch2Idx = -1;
        //
        //        for (int i = 0; i < codes.Count; i++)
        //        {
        //            if (codes[i].opcode == OpCodes.Ldc_I4_S && (sbyte)codes[i].operand == 20)
        //            {
        //                patch1Idx = i;
        //            }
        //           
        //            if (codes[i].opcode == OpCodes.Ldc_I4_S && (sbyte)codes[i].operand == 10)
        //            {
        //                patch2Idx = i;
        //            }
        //        }
        //
        //        if (patch1Idx != -1)
        //        {
        //            codes[patch1Idx] = new CodeInstruction(OpCodes.Ldc_I4_S, (sbyte)0);
        //        }
        //        if (patch2Idx != -1)
        //        {
        //            codes[patch2Idx] = new CodeInstruction(OpCodes.Ldc_I4, 9999);
        //        }
        //
        //        return codes;
        //    }
        //}
        [HarmonyPatch(typeof(ForgeryWorkshop), "DuplicateItem")]
        public class DuplicateAllPerfect
        {
            public static bool Prefix(ForgeryWorkshop __instance)
            {
                var sensor = Traverse.Create(__instance).Field("itemSensor").GetValue<TriggerSensor>();
                if (sensor == null || sensor.Detections.Count == 0)
                {
                    return false;
                }

                // Collect all items beforehand to avoid detector changes
                var targets = new List<Pickupable>();
                foreach (GameObject go in sensor.Detections)
                {
                    if (go == null) continue;
                    var pickup = go.GetComponent<Pickupable>();
                    if (pickup != null)
                    {
                        targets.Add(pickup);
                    }
                }

                for (int i = 0; i < targets.Count; i++)
                {
                    Pickupable pickup = targets[i];
                    if (pickup == null || pickup.assignedItem == null || pickup.assignedItem.itemDropPrefab == null)
                    {
                        continue;
                    }

                    // avoid the drops blow up
                    Vector3 spawnPos = pickup.transform.position + new Vector3(0f, 0.5f + i * 0.1f, 0f);

                    NetworkObject spawned = __instance.Runner.Spawn(
                        pickup.assignedItem.itemDropPrefab,
                        spawnPos,
                        Quaternion.identity,
                        null,
                        null,
                        (NetworkSpawnFlags)0
                    );

                    var spawnedPickup = spawned != null ? spawned.GetComponent<Pickupable>() : null;
                    if (spawnedPickup != null)
                    {
                        spawnedPickup.RPC_SetCustomProperty(pickup.customProperty);
                        // no longer call RPC_SetDamage()
                    }
                }

                return false; // skip original DuplicateItem()
            }
        }


        // This seems only work on loading the world
        //
        //[HarmonyPatch(typeof(ForgeryWorkshop), "RPC_SetQuotaTier")]
        //public class NeverSaveQuota
        //{
        //    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        //    {
        //        var codes = new List<CodeInstruction>(instructions);
        //
        //        // Signatures:
        //        // ldarg.0
        //        // call WorldManager::get_Instance()
        //        // ldfld WorldManager::quotaManager
        //        // ldfld QuotaManager::currentTier
        //        // stfld ForgeryWorkshop::usedOnQuota
        //
        //        int start = -1;
        //        for (int i = 0; i < codes.Count - 4; i++)
        //        {
        //            if (codes[i].opcode == OpCodes.Ldarg_0 &&
        //                codes[i + 1].opcode == OpCodes.Call &&
        //                codes[i + 2].opcode == OpCodes.Ldfld &&
        //                codes[i + 3].opcode == OpCodes.Ldfld &&
        //                codes[i + 4].opcode == OpCodes.Stfld)
        //            {
        //                start = i;
        //                break;
        //            }
        //        }
        //
        //        if (start != -1)
        //        {
        //            codes[start] = new CodeInstruction(OpCodes.Ldarg_0);
        //            codes[start + 1].opcode = OpCodes.Ldc_I4_M1;
        //            codes[start + 1].operand = null;
        //            codes[start + 2].opcode = OpCodes.Nop;
        //            codes[start + 3].opcode = OpCodes.Nop;
        //            codes[start + 3].operand = null;
        //            codes[start + 4] = codes[start + 4]; // stfld ForgeryWorkshop::usedOnQuota
        //        }
        //
        //        return codes;
        //    }
        //}
        // So i plan to skip the all rpc, however it might cause some problems ( i guessed :| 
        [HarmonyPatch(typeof(ForgeryWorkshop), ("RPC_SetQuotaTier"))]
        public class NeverSaveQuota
        {
            public static bool Prefix()
            {
                return false;
                // This method skip Network packet sending,
                // may cause bugs in multiplayer mode, never tested
                // for example: items generated out of sync; or can see the item but cannot pick up; 
            }
        }

        [HarmonyPatch(typeof(ForgeryWorkshop), "GetDetectionCount")]
        public class MultiItem
        {
            public static bool Prefix(ref int __result)
            {
                __result = 1;
                return false;
            }
        }
    }
}
