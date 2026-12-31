using System;
using System.Text;
using AltShift.Exodus.GameStates;
using AltShift.Exodus.LifeCycle;
using AltShift.Exodus.Ships;
using AltShift.Exodus.UI;
using AltShift.Internationalization;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BsgGunstarName
{
    /// <summary>Cleans names and applies them to the player's ship.</summary>
    internal static class GunstarName
    {
        public const int MaxLength = 24;

        // The game inserts the name into its texts before it parses them, so these would be read as markup:
        // rich text tags, variables, conditions and nested translations.
        private const string Markup = "<>{}|\\§£";

        private static readonly AccessTools.FieldRef<ShipUI, TextMeshProUGUI> shipUiLabel =
            AccessTools.FieldRefAccess<ShipUI, TextMeshProUGUI>("shipNameText");
        private static readonly AccessTools.FieldRef<ShipViz, TextMeshProUGUI> shipVizLabel =
            AccessTools.FieldRefAccess<ShipViz, TextMeshProUGUI>("shipNameText");
        private static readonly AccessTools.FieldRef<ShipDetailsUi, TMP_Text> shipDetailsLabel =
            AccessTools.FieldRefAccess<ShipDetailsUi, TMP_Text>("shipNameText");
        private static readonly AccessTools.FieldRef<GunStarLifeUi, TMP_Text> fleetStatusLabel =
            AccessTools.FieldRefAccess<GunStarLifeUi, TMP_Text>("shipFleetText");

        /// <summary>Returns the name as it will be used. Empty if nothing usable is left.</summary>
        public static string Clean(string input)
        {
            var result = new StringBuilder();
            foreach (char c in input ?? "")
            {
                if (char.IsWhiteSpace(c))
                {
                    if (result.Length > 0 && result[result.Length - 1] != ' ')
                    {
                        result.Append(' ');
                    }
                }
                else if (!char.IsControl(c) && Markup.IndexOf(c) < 0)
                {
                    result.Append(c);
                }
            }
            if (result.Length > MaxLength)
            {
                // Do not cut a surrogate pair in half.
                result.Length = char.IsHighSurrogate(result[MaxLength - 1]) ? MaxLength - 1 : MaxLength;
            }
            return result.ToString().TrimEnd();
        }

        public static void Rename(ShipState gunstar, string name)
        {
            string previous = gunstar.I18NName;
            gunstar.SetI18NName(name);
            RefreshLabels(gunstar);
            Plugin.Log.LogInfo($"Renamed '{previous}' to '{name}'.");

            // The game saves at this point itself after a repair, for example. Everywhere else its next own save picks the name up.
            if (ExodusRootCoordinator.IsInFleetManagement)
            {
                GameState.ScheduleRunStateSave();
            }
        }

        /// <summary>Labels that are already on screen keep a copy of the old name.</summary>
        private static void RefreshLabels(ShipState gunstar)
        {
            foreach (ShipUI ui in FindAll<ShipUI>())
            {
                SetLabel(shipUiLabel(ui), ui.AttachedObject, gunstar);
            }
            foreach (ShipViz viz in FindAll<ShipViz>())
            {
                SetLabel(shipVizLabel(viz), viz.AttachedObject, gunstar);
            }
            foreach (ShipDetailsUi details in FindAll<ShipDetailsUi>())
            {
                SetLabel(shipDetailsLabel(details), details.AttachedObject, gunstar);
            }
            foreach (GunStarLifeUi status in FindAll<GunStarLifeUi>())
            {
                SetLabel(fleetStatusLabel(status), status.AttachedObject, gunstar, I18n.Tr("gunstar.fleet.status.label", "NAME", gunstar.I18NName));
            }
        }

        private static T[] FindAll<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private static void SetLabel(TMP_Text label, object attached, ShipState gunstar, string text = null)
        {
            if (label != null && ReferenceEquals(attached, gunstar))
            {
                label.text = text ?? gunstar.I18NName;
            }
        }
    }

    /// <summary>Only runs when a fleet is created, not when a save is loaded, so a renamed ship keeps its name.</summary>
    [HarmonyPatch(typeof(FleetState), "SetupGunstar")]
    internal static class DefaultNamePatch
    {
        private static void Postfix(FleetState __instance)
        {
            string name = GunstarName.Clean(Plugin.DefaultName.Value);
            if (name.Length > 0)
            {
                __instance.MainShipState.SetI18NName(name);
            }
        }
    }
}
