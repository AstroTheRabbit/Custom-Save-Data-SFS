using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SFS.World;
using UnityEngine;

namespace CustomSaveData
{
    public class CustomWorldSave : WorldSave
    {
        /// <summary>
        /// The custom data of a <c>CustomWorldSave</c>. Do not access directly; use <c>CustomWorldSave.AddCustomData</c> and <c>CustomWorldSave.GetCustomData</c> instead.
        /// </summary>
        [JsonProperty("customData")]
        internal Dictionary<string, JToken> CustomData = new Dictionary<string, JToken>();

        public CustomWorldSave(WorldSave save) : base(save.version, save.career, save.astronauts, save.state, save.rockets, save.branches, save.completeLogs, save.completeChallenges) {}

        public void AddCustomData(string fileName, object data)
        {
            CustomData.Add(fileName, JToken.FromObject(data, Entrypoint.JsonSerializer));
        }

        public void RemoveCustomData(string fileName)
        {
            CustomData.Remove(fileName);
        }

        public bool GetCustomData<TD>(string fileName, out TD data)
        {
            if (CustomData.TryGetValue(fileName, out JToken token))
            {
                if (token.ToObject<TD>() is TD typedData)
                {
                    data = typedData;
                    return true;
                }
            }
            data = default;
            return false;
        }
    }

    public class CustomWorldSaveHelper
    {
        /// <summary>
        /// Called when an empty <c>CustomWorldSave</c> is created. This occurs when a new world's 'Persistent' save is first created, and can be used to initialise your custom data.
        /// </summary>
        [UsedImplicitly]
        public event Action<CustomWorldSave> OnEmpty;
        /// <summary>
        /// Called before a <c>CustomWorldSave</c> is saved. Can be used to add custom data to the <c>CustomWorldSave</c> before it is saved.
        /// </summary>
        [UsedImplicitly]
        public event Action<CustomWorldSave> OnSave;

        /// <summary>
        /// Called after <c>CustomWorldSave</c> is loaded. Can be used to load custom data from <c>CustomWorldSave</c>.
        /// </summary>
        [UsedImplicitly]
        public event Action<CustomWorldSave> OnLoad;

        internal void Invoke_OnEmpty(CustomWorldSave worldSave)
        {
            try
            {
                OnEmpty?.Invoke(worldSave);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        internal void Invoke_OnSave(CustomWorldSave worldSave)
        {
            try
            {
                OnSave?.Invoke(worldSave);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        internal void Invoke_OnLoad(CustomWorldSave worldSave)
        {
            try
            {
                OnLoad?.Invoke(worldSave);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}