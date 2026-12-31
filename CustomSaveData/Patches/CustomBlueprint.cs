using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SFS;
using SFS.Builds;
using SFS.Parsers.Json;
using SFS.Translations;
using SFS.World;

namespace CustomSaveData.Patches
{
    internal static class Patches_CustomBlueprint
    {
        /// <summary>
        /// Invokes the blueprint helper's `OnSave` event when a blueprint is created.
        /// </summary>
        [HarmonyPatch(typeof(BuildState), nameof(BuildState.GetBlueprint))]
        public static class BuildState_GetBlueprint
        {
            public static void Postfix(ref Blueprint __result)
            {
                CustomBlueprint res = new CustomBlueprint(__result);
                Entrypoint.BlueprintHelper.Invoke_OnSave(res);
                __result = res;
            }
        }

        /// <summary>
        /// Converts vanilla blueprints into custom blueprints when they are loaded.
        /// </summary>
        [HarmonyPatch(typeof(Blueprint), nameof(Blueprint.TryLoad))]
        public static class Blueprint_TryLoad
        {
            public static bool Prefix(IFolder path, I_MsgLogger errorLogger, ref Blueprint blueprint, out bool __result)
            {
                if (path.Exists() && JsonWrapper.TryLoadJson(path.GetFile("Blueprint.txt"), out CustomBlueprint customBlueprint))
                {
                    blueprint = customBlueprint;
                    __result = true;
                }
                else
                {
                    errorLogger.Log(Loc.main.Load_Failed.InjectField(Loc.main.Blueprint, "filetype").Inject(path.Path, "filepath"));
                    blueprint = null;
                    __result = false;
                }
                return false;
            }
        }

        /// <summary>
        /// Converts example rocket blueprints into custom blueprints when they are loaded.
        /// </summary>
        [HarmonyPatch]
        public static class BuildManager_OpenExampleRocketsMenu
        {
            public static MethodBase TargetMethod()
            {
                Type type = AccessTools.Inner(typeof(BuildManager), "<>c__DisplayClass50_0");
                return AccessTools.Method(type, "<OpenExampleRocketsMenu>b__1");
            }
            
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                MethodInfo method = AccessTools.Method(typeof(JsonWrapper), nameof(JsonWrapper.FromJson)).MakeGenericMethod(typeof(Blueprint));
                foreach (CodeInstruction code in instructions)
                {
                    yield return code;
                    if (code.Calls(method))
                    {
                        yield return CodeInstruction.Call
                        (
                            typeof(BuildManager_OpenExampleRocketsMenu),
                            nameof(Convert)
                        );
                    }
                }
            }

            public static CustomBlueprint Convert(Blueprint blueprint)
            {
                return new CustomBlueprint(blueprint);
            }
        }

        /// <summary>
        /// Invokes the blueprint helper's `OnLoad` event when a blueprint is loaded.
        /// </summary>
        [HarmonyPatch(typeof(BuildState), nameof(BuildState.LoadBlueprint))]
        public static class BuildState_LoadBlueprint
        {
            public static void Postfix(Blueprint blueprint)
            {
                Entrypoint.BlueprintHelper.Invoke_OnLoad(blueprint as CustomBlueprint);
            }
        }

        /// <summary>
        /// Invokes the blueprint helper's `OnLaunch` event when a blueprint is launched.
        /// </summary>
        [HarmonyPatch(typeof(RocketManager), nameof(RocketManager.SpawnBlueprint))]
        public static class RocketManager_SpawnBlueprint
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                foreach (CodeInstruction code in instructions)
                {
                    if (code.opcode == OpCodes.Ret)
                    {
                        MethodInfo getter = AccessTools.PropertyGetter(typeof(Entrypoint), nameof(Entrypoint.BlueprintHelper));
                        MethodInfo method = AccessTools.Method(typeof(CustomBlueprintHelper), nameof(CustomBlueprintHelper.Invoke_OnLaunch));
                        
                        // Load `Main.BlueprintHelper`.
                        yield return new CodeInstruction(OpCodes.Call, getter);
                        // Load `Blueprint`.
                        yield return new CodeInstruction(OpCodes.Ldarg_0);
                        // Load `Rocket[]`.
                        yield return new CodeInstruction(OpCodes.Ldloc_3);
                        // Load `Part[]`.
                        yield return new CodeInstruction(OpCodes.Ldloc_0);
                        // Call `CustomBlueprintHelper.Invoke_OnLaunch`.
                        yield return new CodeInstruction(OpCodes.Call, method);
                    }

                    yield return code;
                }
            }
        }
    }
}