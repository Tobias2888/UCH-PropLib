using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace UCHPropLib
{
    [BepInPlugin(Guid, "UCH Prop Library", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "tobias.uch.proplib";
        public const string Version = "1.1.1";

        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            new Harmony(Guid).PatchAll();
        }
    }
}
