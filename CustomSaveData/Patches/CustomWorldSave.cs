using System;
using System.Collections.Generic;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using SFS.Parsers.Json;
using SFS.World;
using SFS.WorldBase;

namespace CustomSaveData.Patches
{
    internal static class Patches_CustomWorldSave
    {
        public const string DataFolder = "Custom Save Data";
        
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
        
        /// <summary>
        /// Loads saved custom data into the custom world save.
        /// </summary>
        [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.TryLoad))]
        public static class WorldSave_TryLoad
        {
            public static void Postfix(IFolder path, ref WorldSave worldSave)
            {
                path = path.GetFolder(DataFolder);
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
        /// Invokes the world save helper's `OnSave` event when a world save is created.
        /// </summary>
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
        
        /// <summary>
        /// Invokes the world save helper's `OnSave` event when a world save is created, and saves the world save's custom data to their respective files.
        /// </summary>
        [HarmonyPatch(typeof(WorldSave), nameof(WorldSave.Save))]
        public static class WorldSave_Save
        {
            public static void Postfix(IFolder path, WorldSave worldSave)
            {
                path = path.GetFolder(DataFolder);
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

        [HarmonyPatch(typeof(SavingCache), nameof(SavingCache.GetCopy), typeof(WorldSave))]
        public static class SavingCache_GetCopy
        {
            public static void Postfix(WorldSave a, ref WorldSave __result)
            {
                CustomWorldSave cws = new CustomWorldSave(__result);
                if (a is CustomWorldSave b)
                    cws.CustomData = b.CustomData;
                else
                    throw new ArgumentException($"`{nameof(a)}` is not a `{nameof(CustomWorldSave)}`!");
                __result = cws;
            }
        }
    }
}