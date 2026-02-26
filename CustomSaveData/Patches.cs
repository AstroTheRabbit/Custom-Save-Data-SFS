using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using SFS;
using SFS.Builds;
using SFS.Parsers.Json;
using SFS.Stats;
using SFS.Translations;
using SFS.World;
using SFS.WorldBase;

// ReSharper disable InconsistentNaming

namespace CustomSaveData
{
    public static class Patches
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
                Type type = AccessTools.FirstInner(typeof(BuildManager), t => t.Name == "<>c__DisplayClass49_0");
                return AccessTools.FirstMethod(type, m => m.Name == "<OpenExampleRocketsMenu>b__1");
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
                List<CodeInstruction> codes = instructions.ToList();
                for (int i = 0; i < codes.Count; i++)
                {
                    if (codes[i].opcode == OpCodes.Ret)
                    {
                        codes.InsertRange
                        (
                            i,
                            new[]
                            {
                                // Load `Main.BlueprintHelper`.
                                new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Entrypoint), nameof(Entrypoint.BlueprintHelper))),
                                // Load `Blueprint`.
                                new CodeInstruction(OpCodes.Ldarg_0),
                                // Load `Rocket[]`.
                                new CodeInstruction(OpCodes.Ldloc_3),
                                // Load `Part[]`.
                                new CodeInstruction(OpCodes.Ldloc_0),
                                // Call `CustomBlueprintHelper.Invoke_OnLaunch`.
                                new CodeInstruction(OpCodes.Callvirt, AccessTools.Method(typeof(CustomBlueprintHelper), nameof(CustomBlueprintHelper.Invoke_OnLaunch))),
                            }
                        );
                        break;
                    }
                }
                return codes;
            }
        }

        /// <summary>
        /// Invokes the rocket save helper's `OnLoad` event when a rocket save is loaded.
        /// </summary>
        [HarmonyPatch(typeof(RocketManager), nameof(RocketManager.LoadRocket))]
        public static class RocketManager_LoadRocket
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                List<CodeInstruction> codes = instructions.ToList();
                for (int i = 0; i < codes.Count; i++)
                {
                    if (codes[i].Calls(typeof(StatsRecorder).GetMethod(nameof(StatsRecorder.Load))))
                    {
                        // * Inserts `Main.RocketSaveHelper.Invoke_OnLoad`.
                        codes.InsertRange
                        (
                            i + 1,
                            new[]
                            {
                                // Load `Main.RocketSaveHelper`.
                                new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Entrypoint), nameof(Entrypoint.RocketSaveHelper))),
                                // Load `RocketSave`.
                                new CodeInstruction(OpCodes.Ldarg_0),
                                // Load `Rocket`.
                                new CodeInstruction(OpCodes.Ldloc_2),
                                // Call `CustomRocketSaveHelper.Invoke_OnLoad`.
                                CodeInstruction.Call(typeof(CustomRocketSaveHelper), nameof(CustomRocketSaveHelper.Invoke_OnLoad)),
                            }
                        );
                        break;
                    }
                }
                return codes;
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
                Type type = AccessTools.FirstInner(typeof(GameManager), t => t.Name == "<>c");
                return AccessTools.FirstMethod(type, m => m.Name.Contains("b__25_0"));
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
        /// Also loads saved custom data into the custom world save.
        /// </summary>
        [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.TryLoad))]
        public static class WorldSave_TryLoad
        {
            [SuppressMessage("ReSharper", "PossibleNullReferenceException")]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                List<CodeInstruction> codes = instructions.ToList();
                for (int i = 0; i < codes.Count; i++)
                {
                    if (codes[i].opcode == OpCodes.Ldstr && (string) codes[i].operand == "Rockets.txt")
                    {
                        // * Changes `TryLoadJson<RocketSave[]>` to `TryLoadJson<CustomRocketSave[]>`.
                        codes[i + 3].operand = typeof(JsonWrapper)
                            .GetMethod(nameof(JsonWrapper.TryLoadJson), BindingFlags.Public | BindingFlags.Static)
                            .MakeGenericMethod(typeof(CustomRocketSave[]));
                        break;
                    }
                }
                return codes;
            }

            public static void Postfix(IFolder path, ref WorldSave worldSave)
            {
                path = path.GetFolder("Custom Save Data");
                CustomWorldSave save = new CustomWorldSave(worldSave);
                if (path.Exists())
                {
                    foreach (IFile child in path.GetFiles())
                    {
                        if (JsonWrapper.TryLoadJson(child, out JToken json))
                        {
                            save.CustomData.Add(child.Name, json);
                        }
                    }
                }
                worldSave = save;
            }
        }

        /// <summary>
        /// Invokes the world save helper's `OnEmpty` event when an empty save is created.
        /// </summary>
        [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.CreateEmptyQuicksave))]
        public static class WorldSave_CreateEmptyQuicksave
        {
            public static void Postfix(ref WorldSave __result)
            {
                CustomWorldSave save = new CustomWorldSave(__result);
                __result = save;
                Entrypoint.WorldSaveHelper.Invoke_OnEmpty(save);
            }
        }

        /// <summary>
        /// Invokes the world save helper's `OnSave` event when a world save is created, and saves the world save's custom data to their respective files.
        /// </summary>
        [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.Save))]
        public static class WorldSave_Save
        {
            public static void Postfix(IFolder path, WorldSave worldSave)
            {
                path = path.GetFolder("Custom Save Data");
                if (path.Exists())
                {
                    // * Delete any old custom save files if over-writing a previous world save.
                    path.Delete();
                }
                path.Create();

                if (worldSave is CustomWorldSave save)
                {
                    foreach (KeyValuePair<string, JToken> kvp in save.CustomData)
                    {
                        IFile fullPath = path.GetFile(kvp.Key);
                        JsonWrapper.SaveAsJson(fullPath, kvp.Value, false);
                    }
                }
            }
        }

        /// <summary>
        /// Invokes the world save helper's `OnLoad` event when a world save is loaded.
        /// </summary>
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadSave))]
        public static class GameManager_LoadSave
        {
            public static void Postfix(WorldSave save)
            {
                Entrypoint.WorldSaveHelper.Invoke_OnLoad(save as CustomWorldSave);
            }
        }

        [HarmonyPatch(typeof(SavingCache), nameof(SavingCache.GetCopy), typeof(WorldSave))]
        public static class SavingCache_GetCopy
        {
            public static void Postfix(WorldSave a, ref WorldSave __result)
            {
                CustomWorldSave cws = new CustomWorldSave(__result);
                if (a is CustomWorldSave b)
                    cws.CustomData = b.CustomData;
                __result = cws;
            }
        }

        [HarmonyPatch(typeof(GameManager), "CreateWorldSave")]
        public static class GameManager_CreateWorldSave_WorldSave
        {
            public static void Postfix(ref WorldSave __result)
            {
                CustomWorldSave save = new CustomWorldSave(__result);
                Entrypoint.WorldSaveHelper.Invoke_OnSave(save);
                __result = save;
            }
        }
    }
}