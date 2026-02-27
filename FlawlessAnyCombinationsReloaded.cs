// ============================================================================
//  FlawlessAnyCombinationsReloaded  v1.1.0
//  BepInEx 5 plugin for Mad Games Tycoon 2
//
//  Rewrite of "FlawlessAnyCombinations" by Aerin_the_Lion.
//  Removes all combination penalties from game reviews so that any genre,
//  theme, target-group, design-focus, design-direction, and work-priority
//  combination is treated as optimal.
//
//  Key changes from the original:
//   - Replaced fragile Transpilers (hardcoded IL indices) with safe
//     Prefix + Postfix pattern  ──  no more crashes after game updates.
//   - Work Priority no longer permanently overwrites genre weight arrays
//     ──  save data is never corrupted.
//   - Config sections/keys kept identical for drop-in upgrade.
// ============================================================================

using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace FlawlessAnyCombinationsReloaded
{
    [BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
    [BepInProcess("Mad Games Tycoon 2.exe")]
    public class Plugin : BaseUnityPlugin
    {
        // Same GUID as the original for seamless config migration
        public const string PLUGIN_GUID    = "me.Aerin_the_Lion.Mad_Games_Tycoon_2.plugins.FlawlessAnyCombinations";
        public const string PLUGIN_NAME    = "Flawless Any Combinations Reloaded";
        public const string PLUGIN_VERSION = "1.1.0";

        internal static new ManualLogSource Logger;

        // ----- Config entries (section + key match original exactly) -----
        public static ConfigEntry<bool> CFG_Enabled;
        public static ConfigEntry<bool> CFG_DisableGenreCombination;
        public static ConfigEntry<bool> CFG_DisableSubgenreImpact;
        public static ConfigEntry<bool> CFG_DisableThemesCombination;
        public static ConfigEntry<bool> CFG_DisableTargetGroupCombination;
        public static ConfigEntry<bool> CFG_DisableDesignFocus;
        public static ConfigEntry<bool> CFG_DisableDesignDirection;
        public static ConfigEntry<bool> CFG_DisableWorkPriority;

        private Harmony harmony;

        private void Awake()
        {
            Logger = base.Logger;

            // ---- Config binding (sections/keys identical to original) ----

            CFG_Enabled = Config.Bind(
                "0. MOD Settings",
                "Activate the MOD", true,
                "Enable or disable the mod entirely.");

            CFG_DisableGenreCombination = Config.Bind(
                "1. Genre Combination Settings",
                "Disable Genre Combination", true,
                "When enabled, any genre+subgenre combination counts as valid (no score penalty).");

            CFG_DisableSubgenreImpact = Config.Bind(
                "1. Genre Combination Settings",
                "Disable Subgenre Impact", true,
                "When enabled, the subgenre requirement is removed entirely.");

            CFG_DisableThemesCombination = Config.Bind(
                "2. Themes Combination Settings",
                "Disable Themes Combination", true,
                "When enabled, any theme+genre combination counts as valid (no score penalty).");

            CFG_DisableTargetGroupCombination = Config.Bind(
                "3. Target Group Combination Settings",
                "Disable Target Group Combination", true,
                "When enabled, any target group+genre combination counts as valid (no score penalty).");

            CFG_DisableDesignFocus = Config.Bind(
                "4. Design Focus Combination Settings",
                "Disable Design Focus Combination", true,
                "When enabled, design focus sliders no longer penalise review scores.");

            CFG_DisableDesignDirection = Config.Bind(
                "5. Design Direction Combination Settings",
                "Disable Design Direction Combination", true,
                "When enabled, design direction sliders no longer penalise review scores.");

            CFG_DisableWorkPriority = Config.Bind(
                "6. Work Priority Combination Settings",
                "Disable Work Priority Combination(Unstable)", true,
                "When enabled, work priority weights are temporarily equalised during " +
                "review calculation. (Safe — no longer modifies save data.)");

            Config.SettingChanged += (_, args) =>
                Logger.LogInfo($"Config changed: [{args.ChangedSetting.Definition.Section}] " +
                               $"{args.ChangedSetting.Definition.Key} = {args.ChangedSetting.BoxedValue}");

            // ---- Harmony patching ----
            harmony = new Harmony(PLUGIN_GUID);
            try
            {
                harmony.PatchAll();
                Logger.LogInfo($"{PLUGIN_NAME} v{PLUGIN_VERSION} loaded — Enabled: {CFG_Enabled.Value}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error during patching: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void OnDestroy() => harmony?.UnpatchSelf();
    }

    // =====================================================================
    //  Harmony Patches
    // =====================================================================
    [HarmonyPatch]
    internal static class Patches
    {
        // -----------------------------------------------------------------
        //  Backup storage for CalcReview  (Prefix saves → Postfix restores)
        //  Unity is single-threaded, so static fields are safe.
        // -----------------------------------------------------------------
        private const int PERFECT_FOCUS = 999;

        private static int[]  _backupDesignschwerpunkt;
        private static int[]  _backupDesignausrichtung;
        private static float  _backupGameplay;
        private static float  _backupGraphic;
        private static float  _backupSound;
        private static float  _backupControl;
        private static bool   _workPriorityPatched;

        // =================================================================
        //  1. Genre Combination  —  Prefix on genres.IsGenreCombination
        //
        //  Original checks genres_COMBINATION[genre_, subgenre_] table.
        //  When disabled, any genre+subgenre pair is treated as valid.
        // =================================================================
        [HarmonyPrefix]
        [HarmonyPatch(typeof(genres), nameof(genres.IsGenreCombination))]
        static bool GenreCombination_Prefix(genres __instance, int genre_, int subgenre_, ref bool __result)
        {
            if (!Plugin.CFG_Enabled.Value) return true;

            // Subgenre disabled → genre always counts as valid
            if (Plugin.CFG_DisableSubgenreImpact.Value)
            {
                __result = true;
                return false;
            }

            // Genre Combination disabled → valid if both indices exist (skip combo table)
            if (Plugin.CFG_DisableGenreCombination.Value)
            {
                __result = genre_ >= 0 && subgenre_ >= 0;
                return false;
            }

            // Both features off → run original method
            return true;
        }

        // =================================================================
        //  2. Theme Combination  —  Prefix on themes.IsThemesFitWithGenre
        //
        //  Original checks themes_FITGENRE[theme_, genre_] table.
        //  When disabled, any theme+genre pair is treated as fitting.
        // =================================================================
        [HarmonyPrefix]
        [HarmonyPatch(typeof(themes), nameof(themes.IsThemesFitWithGenre))]
        static bool ThemeCombination_Prefix(int theme_, int genre_, ref bool __result)
        {
            if (!Plugin.CFG_Enabled.Value) return true;
            if (!Plugin.CFG_DisableThemesCombination.Value) return true;

            __result = true;
            return false;
        }

        // =================================================================
        //  3. Target Group  —  Prefix on genres.IsTargetGroup
        //
        //  Original checks genres_TARGETGROUP[genre_, group_] table.
        //  When disabled, every target group is valid for every genre.
        // =================================================================
        [HarmonyPrefix]
        [HarmonyPatch(typeof(genres), nameof(genres.IsTargetGroup))]
        static bool TargetGroup_Prefix(int genre_, int group_, ref bool __result)
        {
            if (!Plugin.CFG_Enabled.Value) return true;
            if (!Plugin.CFG_DisableTargetGroupCombination.Value) return true;

            __result = true;
            return false;
        }

        // =================================================================
        //  4–6. CalcReview  —  Prefix + Postfix on gameScript.CalcReview
        //
        //  This replaces THREE original patches:
        //    • Two Transpilers that used hardcoded IL indices (crash on update)
        //    • One Prefix that permanently overwrote genre weight arrays
        //
        //  Strategy:
        //    Prefix  – backup game state, inject "perfect" values
        //    (original CalcReview runs with no penalties)
        //    Postfix – restore original values so save data is untouched
        // =================================================================

        [HarmonyPrefix]
        [HarmonyPatch(typeof(gameScript), nameof(gameScript.CalcReview))]
        static void CalcReview_Prefix(gameScript __instance)
        {
            if (!Plugin.CFG_Enabled.Value) return;

            try
            {
                // --- Design Focus -----------------------------------------------
                // Penalty fires when:  Designschwerpunkt[j] < GetFocus(j, maingenre, subgenre)
                // Setting every slot to PERFECT_FOCUS guarantees >= GetFocus → no penalty.
                if (Plugin.CFG_DisableDesignFocus.Value && __instance.Designschwerpunkt != null)
                {
                    _backupDesignschwerpunkt = (int[])__instance.Designschwerpunkt.Clone();
                    for (int i = 0; i < __instance.Designschwerpunkt.Length; i++)
                        __instance.Designschwerpunkt[i] = PERFECT_FOCUS;
                }
                else
                {
                    _backupDesignschwerpunkt = null;
                }

                // --- Design Direction --------------------------------------------
                // Penalty fires when:  |Designausrichtung[k] - GetAlign(k, ...)| > 0
                // Setting each slot to the expected GetAlign value → diff = 0 → no penalty.
                if (Plugin.CFG_DisableDesignDirection.Value && __instance.Designausrichtung != null
                    && __instance.genres_ != null)
                {
                    _backupDesignausrichtung = (int[])__instance.Designausrichtung.Clone();
                    for (int i = 0; i < __instance.Designausrichtung.Length; i++)
                        __instance.Designausrichtung[i] = __instance.genres_.GetAlign(
                            i, __instance.maingenre, __instance.subgenre);
                }
                else
                {
                    _backupDesignausrichtung = null;
                }

                // --- Work Priority -----------------------------------------------
                // Formula:  num6 += numX * 0.01f * genres_.genres_GAMEPLAY[maingenre] (etc.)
                // Setting all 4 weights to 25f → equal weighting (sum = 100), no genre bias.
                // We RESTORE these in Postfix → no save corruption.
                _workPriorityPatched = false;
                if (Plugin.CFG_DisableWorkPriority.Value && __instance.genres_ != null)
                {
                    int mg = __instance.maingenre;
                    if (mg >= 0 && mg < __instance.genres_.genres_GAMEPLAY.Length)
                    {
                        _backupGameplay = __instance.genres_.genres_GAMEPLAY[mg];
                        _backupGraphic  = __instance.genres_.genres_GRAPHIC[mg];
                        _backupSound    = __instance.genres_.genres_SOUND[mg];
                        _backupControl  = __instance.genres_.genres_CONTROL[mg];

                        __instance.genres_.genres_GAMEPLAY[mg] = 25f;
                        __instance.genres_.genres_GRAPHIC[mg]  = 25f;
                        __instance.genres_.genres_SOUND[mg]    = 25f;
                        __instance.genres_.genres_CONTROL[mg]  = 25f;

                        _workPriorityPatched = true;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError($"CalcReview_Prefix error (rolling back): {ex.Message}");
                RestoreCalcReviewState(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(gameScript), nameof(gameScript.CalcReview))]
        static void CalcReview_Postfix(gameScript __instance)
        {
            RestoreCalcReviewState(__instance);
        }

        /// <summary>
        /// Restores all game state modified by CalcReview_Prefix.
        /// Called by both Postfix (normal path) and Prefix catch (error path).
        /// </summary>
        private static void RestoreCalcReviewState(gameScript instance)
        {
            // --- Restore Design Focus ---
            if (_backupDesignschwerpunkt != null)
            {
                Array.Copy(_backupDesignschwerpunkt, instance.Designschwerpunkt,
                           _backupDesignschwerpunkt.Length);
                _backupDesignschwerpunkt = null;
            }

            // --- Restore Design Direction ---
            if (_backupDesignausrichtung != null)
            {
                Array.Copy(_backupDesignausrichtung, instance.Designausrichtung,
                           _backupDesignausrichtung.Length);
                _backupDesignausrichtung = null;
            }

            // --- Restore Work Priority ---
            if (_workPriorityPatched)
            {
                int mg = instance.maingenre;
                instance.genres_.genres_GAMEPLAY[mg] = _backupGameplay;
                instance.genres_.genres_GRAPHIC[mg]  = _backupGraphic;
                instance.genres_.genres_SOUND[mg]    = _backupSound;
                instance.genres_.genres_CONTROL[mg]  = _backupControl;
                _workPriorityPatched = false;
            }
        }
    }
}
