using System.Collections.Generic;
using CityBuilder.Core;
using CityBuilder.Ships;
using CityBuilder.UI;
using UnityEngine.InputSystem;

namespace CityBuilder.Tutorial
{
    /// <summary>
    /// The tutorial's analytics (the user's stage 1, 2026-12-06; card analytics.md): `tutorial_begin`, one event per
    /// step done -- «tut_NN_what» with `sec` (the step's seconds) and `taps` (screen presses during it: more than the
    /// one needed = the player hunted for it) --, the moments inside a step the user listed (the Barracks tapped, the
    /// hire buttons, the ship picked, the point by the orcs' island), `tutorial_complete`, and leaving: `tut_to_menu`
    /// after the victory, `tutorial_quit {step}` midway.
    /// </summary>
    public partial class TutorialDirector
    {
        // the events by step, in the order they are done (Done has none: it is tutorial_complete)
        private static readonly string[] StepEvents =
        {
            "tut_01_hall_built", "tut_02_hovel_built", "tut_03_people_seen", "tut_04_person_tap", "tut_05_wood_gathered",
            "tut_06_person_tap2", "tut_07_stone_gathered", "tut_08_barracks_built", "tut_09_soldier_hired",
            "tut_10_raid_beaten", "tut_11_shipyard_built", "tut_12_ship_hired", "tut_13_king_tap", "tut_14_king_boarded",
            "tut_15_soldier_tap", "tut_16_soldier_boarded", "tut_17_ship_sailed", "tut_18_troops_landed",
            "tut_19_guards_killed", "tut_20_tower_destroyed", "tut_21_portal_destroyed",
        };

        private bool _entered;
        private int _taps;
        private readonly HashSet<string> _moments = new HashSet<string>();

        /// <summary>
        /// Called on every Enter: the step left is logged (the first Enter: the start). False = the same step again
        /// (the victory enters Done after Update already did): nothing to do.
        /// </summary>
        private bool StepLogged(Step next)
        {
            if (!_entered)
            {
                _entered = true;
                GameAnalytics.Log("tutorial_begin");
                return true;
            }
            if (next == Current) return false;
            var index = (int)Current;
            if (index >= 0 && index < StepEvents.Length)
                GameAnalytics.Log(StepEvents[index], "sec", UnityEngine.Mathf.RoundToInt(_stepTime), "taps", _taps);
            _taps = 0;
            if (next == Step.Done) GameAnalytics.Log("tutorial_complete");
            return true;
        }

        private void CountTaps()
        {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame) _taps++;
            Moments();
        }

        /// <summary>Once per run each: the moments inside a step that no step change shows.</summary>
        private void Moment(string name)
        {
            if (_moments.Add(name)) GameAnalytics.Log(name);
        }

        private void Moments()
        {
            if (Current == Step.Soldier && BuildingFocus.Instance != null && BuildingFocus.Instance.Current != null
                && BuildingFocus.Instance.Current.Data != null && BuildingFocus.Instance.Current.Data.buildingName == Buildings.BuildingIds.Barracks)
                Moment("tut_09a_barracks_tap");
            // the tree / the boulder tapped: the person took the order (the step ends when it is gathered)
            if (Current == Step.WoodSend && _sent) Moment("tut_05a_tree_tap");
            if (Current == Step.StoneSend && _sent) Moment("tut_07a_stone_tap");
            if (Current == Step.Sail)
            {
                if (ShipInput.Selected != null) Moment("tut_17a_ship_tap");
                if (TutorialRules.SailOrdered) Moment("tut_17b_point_tap");
            }
        }

        /// <summary>A hire button pressed (FocusHireBar.Tap): the soldier's or the ship's.</summary>
        public static void HireTapped(bool ship)
        {
            if (Instance != null) Instance.Moment(ship ? "tut_12a_ship_hire_tap" : "tut_09b_soldier_hire_tap");
        }

        /// <summary>Out to the main menu: after the victory, or midway (with the step it was left on).</summary>
        public static void LeftToMenu()
        {
            if (Instance == null) return;
            if (Instance.Current == Step.Done) GameAnalytics.Log("tut_to_menu");
            else GameAnalytics.Log("tutorial_quit", "step", (int)Instance.Current + 1);
        }
    }
}
