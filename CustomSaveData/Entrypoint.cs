using System.Collections.Generic;
using HarmonyLib;
using ModLoader;
using Newtonsoft.Json;
using SFS.IO;
using UITools;

namespace CustomSaveData
{
    public class Entrypoint : Mod, IUpdatable
    {
        public static Entrypoint Main { get; private set; }
        
        public override string ModNameID => "customsavedata";
        public override string DisplayName => "Custom Save Data";
        public override string Author => "Astro The Rabbit";
        public override string MinimumGameVersionNecessary => "1.6.00.16";
        public override string ModVersion => "1.4";
        public override string Description => "A helper mod for saving and loading custom data to blueprints, rockets, and world saves.";

        public Dictionary<string, FilePath> UpdatableFiles => new Dictionary<string, FilePath>
        {
            {
                "https://github.com/AstroTheRabbit/Custom-Save-Data-SFS/releases/latest/download/CustomSaveData.dll",
                new FolderPath(ModFolder).ExtendToFile("CustomSaveData.dll")
            }
        };

        internal static readonly JsonSerializer JsonSerializer = new JsonSerializer
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
            Converters = { new Double2Converter() },
        };

        private CustomBlueprintHelper blueprintHelper;
        public static CustomBlueprintHelper BlueprintHelper => Main.blueprintHelper ?? (Main.blueprintHelper = new CustomBlueprintHelper());

        private CustomRocketSaveHelper rocketSaveHelper;
        public static CustomRocketSaveHelper RocketSaveHelper => Main.rocketSaveHelper ?? (Main.rocketSaveHelper = new CustomRocketSaveHelper());

        private CustomWorldSaveHelper worldSaveHelper;
        public static CustomWorldSaveHelper WorldSaveHelper => Main.worldSaveHelper ?? (Main.worldSaveHelper = new CustomWorldSaveHelper());

        public override void Early_Load()
        {
            new Harmony(ModNameID).PatchAll();
            Main = this;
        }
    }
}
