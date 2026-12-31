using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SFS.Parsers.Json;
using SFS.Stats;
using SFS.World;

namespace CustomSaveData.Patches
{
    internal static class Patches_CustomRocketSave
    {
        /// <summary>
        /// Invokes the rocket save helper's `OnLoad` event when a rocket save is loaded.
        /// </summary>
        [HarmonyPatch(typeof(RocketManager), nameof(RocketManager.LoadRocket))]
        public static class RocketManager_LoadRocket
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                MethodInfo method_ref = AccessTools.Method(typeof(StatsRecorder), nameof(StatsRecorder.Load));
                MethodInfo getter = AccessTools.PropertyGetter(typeof(Entrypoint), nameof(Entrypoint.RocketSaveHelper));
                MethodInfo method = AccessTools.Method(typeof(CustomRocketSaveHelper), nameof(CustomRocketSaveHelper.Invoke_OnLoad));
                
                foreach (CodeInstruction code in instructions)
                {
                    yield return code;
                    
                    if (code.Calls(method_ref))
                    {
                        // Load `Main.RocketSaveHelper`.
                        yield return new CodeInstruction(OpCodes.Call, getter);
                        // Load `RocketSave`.
                        yield return new CodeInstruction(OpCodes.Ldarg_0);
                        // Load `Rocket`.
                        yield return new CodeInstruction(OpCodes.Ldloc_2);
                        // Call `CustomRocketSaveHelper.Invoke_OnLoad`.
                        yield return new CodeInstruction(OpCodes.Callvirt, method);
                    }
                }
            }
        }

        /// <summary>
        /// Invokes the rocket save helper's `OnSave` event when a rocket save is saved.
        /// </summary>
        [HarmonyPatch]
        public static class GameManager_CreateWorldSave_RocketSave
        {
            public static MethodBase TargetMethod()
            {
                // * This patch is specifically targeting `(Rocket rocket) => new RocketSave(rocket)` of `GameManager.CreateWorldSave`.
                // ? Patching a compiler-generated method: https://github.com/pardeike/Harmony/issues/536
                Type type = AccessTools.Inner(typeof(GameManager), "<>c");
                return AccessTools.Method(type, "<CreateWorldSave>b__25_0");
            }

            public static void Postfix(Rocket rocket, ref RocketSave __result)
            {
                CustomRocketSave save = new CustomRocketSave(__result);
                Entrypoint.RocketSaveHelper.Invoke_OnSave(save, rocket);
                __result = save;
            }
        }

        /// <summary>
        /// Converts vanilla rocket saves into custom rocket saves when they are loaded.
        /// </summary>
        [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.TryLoad))]
        public static class WorldSave_TryLoad
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                MethodInfo method_generic = AccessTools.Method(typeof(JsonWrapper), nameof(JsonWrapper.TryLoadJson));
                MethodInfo method_old = method_generic.MakeGenericMethod(typeof(RocketSave[]));
                MethodInfo method_new = method_generic.MakeGenericMethod(typeof(CustomRocketSave[]));

                foreach (CodeInstruction code in instructions)
                {
                    // * Changes `TryLoadJson<RocketSave[]>` to `TryLoadJson<CustomRocketSave[]>`.
                    if (code.Calls(method_old))
                        code.operand = method_new;
                    yield return code;
                }
            }
        }
    }
}