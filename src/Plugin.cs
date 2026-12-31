using AltShift.Exodus.GameStates;
using AltShift.Exodus.LifeCycle;
using AltShift.Exodus.Ships;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BsgGunstarName
{
    [BepInPlugin(Guid, "BSG Gunstar Name", "0.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "dev.bsgsh.gunstarname";

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> DefaultName;

        private ConfigEntry<KeyboardShortcut> renameKey;
        private RenameWindow window;

        private void Awake()
        {
            Log = Logger;
            renameKey = Config.Bind("General", "RenameKey", new KeyboardShortcut(KeyCode.F2),
                "Opens the rename window during a run. Combinations work too, for example: N + LeftControl");
            DefaultName = Config.Bind("General", "DefaultName", "",
                "Name for the gunstar of every new run. Leave empty to keep the random names of the game.");
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            window = gameObject.AddComponent<RenameWindow>();
            Log.LogInfo($"Ready. Press {renameKey.Value} during a run to rename your gunstar.");
        }

        private void Update()
        {
            if (!window.IsOpen && renameKey.Value.IsDown() && TryGetGunstar(out ShipState gunstar))
            {
                window.Open(gunstar);
            }
        }

        /// <summary>False in menus, fleet selection, cutscenes and scene transitions.</summary>
        private static bool TryGetGunstar(out ShipState gunstar)
        {
            gunstar = RunState.Current?.FleetState?.MainShipState;
            ExodusRootCoordinator game = ExodusRootCoordinator.Instance;
            return gunstar != null
                && game != null
                && !game.HasInteractionLockers
                && (game.IsCurrentGameContextOfType<FleetManagementGameContext>()
                    || game.IsCurrentGameContextOfType<InteriorRoomGameContext>()
                    || game.IsCurrentGameContextOfType<EventGameContext>()
                    || game.IsCurrentGameContextOfType<FightViewGameContext>());
        }
    }
}
