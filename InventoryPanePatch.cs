using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMProOld;
using TeamCherry.NestedFadeGroup;
using UnityEngine;
using UnityEngine.UI;

namespace SilksongFishingJournal
{
    [HarmonyPatch]
    internal static class InventoryPanePatch
    {
        private const string FishingPaneObjectName = "FishingJournal";

        // InventoryPaneList fields
        private static readonly FieldInfo PanesField = AccessTools.Field(typeof(InventoryPaneList), "panes");

        // InventoryPane fields
        private static readonly FieldInfo PaneListIconField = AccessTools.Field(typeof(InventoryPane), "listIcon");
        private static readonly FieldInfo PanePlayerDataTestField = AccessTools.Field(typeof(InventoryPane), "playerDataTest");
        private static readonly FieldInfo PaneHasNewPdBoolField = AccessTools.Field(typeof(InventoryPane), "hasNewPDBool");
        private static readonly FieldInfo PaneAvailabilityProviderField = AccessTools.Field(typeof(InventoryPane), "availabilityProvider");

        // InventoryPaneInput fields
        private static readonly FieldInfo PaneInputControlField = AccessTools.Field(typeof(InventoryPaneInput), "paneControl");

        // InventoryItemManager fields
        private static readonly FieldInfo MgrDefaultSelectablesField = AccessTools.Field(typeof(InventoryItemManager), "defaultSelectables");
        private static readonly FieldInfo MgrLeftMostSelectablesField = AccessTools.Field(typeof(InventoryItemManager), "leftMostSelectables");
        private static readonly FieldInfo MgrRightMostSelectablesField = AccessTools.Field(typeof(InventoryItemManager), "rightMostSelectables");
        private static readonly FieldInfo MgrNameTextField = AccessTools.Field(typeof(InventoryItemManager), "nameText");
        private static readonly FieldInfo MgrDescriptionTextField = AccessTools.Field(typeof(InventoryItemManager), "descriptionText");
        private static readonly FieldInfo MgrDescriptionLayoutField = AccessTools.Field(typeof(InventoryItemManager), "descriptionLayout");
        private static readonly FieldInfo MgrCursorPrefabField = AccessTools.Field(typeof(InventoryItemManager), "cursorPrefab");
        private static readonly FieldInfo MgrCursorParentOverrideField = AccessTools.Field(typeof(InventoryItemManager), "cursorParentOverride");

        // InventoryItemListManager<,> generic fields resolved per closed type
        private static readonly FieldInfo JournalItemListField = AccessTools.Field(typeof(InventoryItemListManager<JournalEntryItem, EnemyJournalRecord>), "itemList");
        private static readonly FieldInfo JournalTemplateItemField = AccessTools.Field(typeof(InventoryItemListManager<JournalEntryItem, EnemyJournalRecord>), "templateItem");

        private static readonly FieldInfo FishingItemListField = AccessTools.Field(typeof(InventoryItemListManager<FishingJournalEntryItem, Reelbug>), "itemList");
        private static readonly FieldInfo FishingTemplateItemField = AccessTools.Field(typeof(InventoryItemListManager<FishingJournalEntryItem, Reelbug>), "templateItem");

        // JournalItemManager fields
        private static readonly FieldInfo JournalNotesGroupField = AccessTools.Field(typeof(JournalItemManager), "notesGroup");
        private static readonly FieldInfo JournalNotesTextField = AccessTools.Field(typeof(JournalItemManager), "notesText");
        private static readonly FieldInfo JournalEnemySpriteField = AccessTools.Field(typeof(JournalItemManager), "enemySprite");
        private static readonly FieldInfo JournalCompletionParentField = AccessTools.Field(typeof(JournalItemManager), "completionParent");
        private static readonly FieldInfo JournalEncounteredTextField = AccessTools.Field(typeof(JournalItemManager), "encounteredText");
        private static readonly FieldInfo JournalCompletedTextField = AccessTools.Field(typeof(JournalItemManager), "completedText");

        // JournalEntryItem & base fields
        private static readonly FieldInfo EntryEmptyIconField = AccessTools.Field(typeof(JournalEntryItem), "emptyIcon");
        private static readonly FieldInfo EntryStandardFrameField = AccessTools.Field(typeof(JournalEntryItem), "standardFrame");
        private static readonly FieldInfo EntryCompleteFrameField = AccessTools.Field(typeof(JournalEntryItem), "completeFrame");
        private static readonly FieldInfo EntryIconSpriteField = AccessTools.Field(typeof(JournalEntryItem), "iconSprite");
        private static readonly FieldInfo UpdateableNewDotField = AccessTools.Field(typeof(InventoryItemUpdateable), "newDot");
        private static readonly FieldInfo SelectableCursorGlowField = AccessTools.Field(typeof(InventoryItemSelectable), "cursorGlowScale");
        private static readonly FieldInfo SelectableNavOffsetField = AccessTools.Field(typeof(InventoryItemSelectable), "navigationOffset");
        private static readonly FieldInfo DirectionalNextPagesField = AccessTools.Field(typeof(InventoryItemSelectableDirectional), "nextPages");

        [HarmonyPatch(typeof(InventoryPaneList), "Awake")]
        [HarmonyPostfix]
        private static void InventoryPaneList_Awake_Postfix(InventoryPaneList __instance)
        {
            try
            {
                InjectFishingJournalPane(__instance);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Failed to inject Fishing Journal pane: {ex}");
            }
        }

        [HarmonyPatch(typeof(InventoryPane), nameof(InventoryPane.DisplayName), MethodType.Getter)]
        [HarmonyPostfix]
        private static void InventoryPane_DisplayName_Postfix(InventoryPane __instance, ref string __result)
        {
            if (__instance == null)
            {
                return;
            }

            FishingJournalItemManager mgr = __instance.GetComponent<FishingJournalItemManager>();
            if (mgr != null)
            {
                __result = mgr.GetPaneTitle();
            }
        }

        private static void InjectFishingJournalPane(InventoryPaneList paneList)
        {
            if (paneList == null || PanesField == null)
            {
                return;
            }

            InventoryPane[] panes = PanesField.GetValue(paneList) as InventoryPane[];
            if (panes == null || panes.Length <= (int)InventoryPaneList.PaneTypes.Journal)
            {
                Plugin.Log.LogWarning("InventoryPaneList.panes array is missing or too short.");
                return;
            }

            // Guard against double injection
            for (int i = 0; i < panes.Length; i++)
            {
                if (panes[i] != null && panes[i].GetComponent<FishingJournalItemManager>() != null)
                {
                    return;
                }
            }

            InventoryPane journalPane = panes[(int)InventoryPaneList.PaneTypes.Journal];
            if (journalPane == null)
            {
                Plugin.Log.LogWarning("Journal pane not found in InventoryPaneList.");
                return;
            }

            // Clone under a temporary inactive holder so ZERO vanilla Awake/OnEnable hooks execute
            // on the clone while we swap JournalItemManager -> FishingJournalItemManager.
            var tempHolder = new GameObject("__FishingJournalTempHolder");
            tempHolder.SetActive(false);

            GameObject cloneGo = null;
            try
            {
                cloneGo = UnityEngine.Object.Instantiate(journalPane.gameObject, tempHolder.transform);
                cloneGo.name = FishingPaneObjectName;

                if (!ConvertClonedJournalPane(cloneGo, journalPane))
                {
                    UnityEngine.Object.Destroy(cloneGo);
                    return;
                }

                // Move under the same parent as Journal pane with identical transform
                cloneGo.transform.SetParent(journalPane.transform.parent, worldPositionStays: false);
                cloneGo.transform.localPosition = journalPane.transform.localPosition;
                cloneGo.transform.localRotation = journalPane.transform.localRotation;
                cloneGo.transform.localScale = journalPane.transform.localScale;
                cloneGo.SetActive(false);

                InventoryPane fishingPane = cloneGo.GetComponent<InventoryPane>();
                if (fishingPane == null)
                {
                    Plugin.Log.LogError("Cloned pane has no InventoryPane component.");
                    UnityEngine.Object.Destroy(cloneGo);
                    return;
                }

                // Append at index 5 (keeping indices 0..4 identical so vanilla PaneTypes & hotkeys remain untouched)
                var newPanes = new InventoryPane[panes.Length + 1];
                Array.Copy(panes, newPanes, panes.Length);
                newPanes[panes.Length] = fishingPane;
                PanesField.SetValue(paneList, newPanes);

                Plugin.Log.LogInfo($"Injected native Fishing Journal pane at index {panes.Length} (total panes: {newPanes.Length}).");

                if (Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
                {
                    DumpPaneDiagnostics(paneList, cloneGo);
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(tempHolder);
            }
        }

        private static bool ConvertClonedJournalPane(GameObject cloneGo, InventoryPane originalJournalPane)
        {
            JournalItemManager oldMgr = cloneGo.GetComponent<JournalItemManager>();
            if (oldMgr == null)
            {
                Plugin.Log.LogError("Cloned Journal pane does not contain JournalItemManager.");
                return false;
            }

            // 1. Read all serialized references from cloned JournalItemManager
            InventoryItemGrid itemList = JournalItemListField?.GetValue(oldMgr) as InventoryItemGrid;
            JournalEntryItem oldTemplate = JournalTemplateItemField?.GetValue(oldMgr) as JournalEntryItem;

            InventoryItemSelectable[] defaultSelectables = MgrDefaultSelectablesField?.GetValue(oldMgr) as InventoryItemSelectable[];
            InventoryItemSelectable[] leftMostSelectables = MgrLeftMostSelectablesField?.GetValue(oldMgr) as InventoryItemSelectable[];
            InventoryItemSelectable[] rightMostSelectables = MgrRightMostSelectablesField?.GetValue(oldMgr) as InventoryItemSelectable[];
            TextMeshPro nameText = MgrNameTextField?.GetValue(oldMgr) as TextMeshPro;
            TextMeshPro descText = MgrDescriptionTextField?.GetValue(oldMgr) as TextMeshPro;
            LayoutGroup descLayout = MgrDescriptionLayoutField?.GetValue(oldMgr) as LayoutGroup;
            InventoryCursor cursorPrefab = MgrCursorPrefabField?.GetValue(oldMgr) as InventoryCursor;
            Transform cursorParentOverride = MgrCursorParentOverrideField?.GetValue(oldMgr) as Transform;

            NestedFadeGroupBase notesGroup = JournalNotesGroupField?.GetValue(oldMgr) as NestedFadeGroupBase;
            TextMeshPro notesText = JournalNotesTextField?.GetValue(oldMgr) as TextMeshPro;
            SpriteRenderer enemySprite = JournalEnemySpriteField?.GetValue(oldMgr) as SpriteRenderer;
            GameObject completionParent = JournalCompletionParentField?.GetValue(oldMgr) as GameObject;
            object encounteredObj = JournalEncounteredTextField?.GetValue(oldMgr);
            object completedObj = JournalCompletedTextField?.GetValue(oldMgr);

            if (itemList == null || oldTemplate == null)
            {
                Plugin.Log.LogError($"Missing itemList ({itemList != null}) or templateItem ({oldTemplate != null}) on cloned Journal pane.");
                return false;
            }

            // 2. Convert template JournalEntryItem -> FishingJournalEntryItem
            FishingJournalEntryItem newTemplate = ConvertEntryTemplate(oldTemplate);

            // Destroy any other stray JournalEntryItem children in itemList
            foreach (JournalEntryItem stray in itemList.GetComponentsInChildren<JournalEntryItem>(true))
            {
                if (stray != null && stray.gameObject != newTemplate.gameObject)
                {
                    UnityEngine.Object.DestroyImmediate(stray.gameObject);
                }
            }

            // Destroy any already-spawned runtime InventoryCursor cloned from JournalPane
            foreach (InventoryCursor existingCursor in cloneGo.GetComponentsInChildren<InventoryCursor>(true))
            {
                if (existingCursor != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingCursor.gameObject);
                }
            }

            // Remove any GenerateJournalNewDot components on the clone (only relevant to Hunter's Journal)
            foreach (GenerateJournalNewDot genDot in cloneGo.GetComponentsInChildren<GenerateJournalNewDot>(true))
            {
                if (genDot != null)
                {
                    UnityEngine.Object.DestroyImmediate(genDot);
                }
            }

            // 3. Remove JournalItemManager and add FishingJournalItemManager
            UnityEngine.Object.DestroyImmediate(oldMgr);
            FishingJournalItemManager newMgr = cloneGo.AddComponent<FishingJournalItemManager>();

            // Transfer base InventoryItemManager / InventoryItemListManager fields
            FishingItemListField?.SetValue(newMgr, itemList);
            FishingTemplateItemField?.SetValue(newMgr, newTemplate);

            InventoryItemSelectable[] remappedDefaults = RemapSelectables(defaultSelectables, oldTemplate, newTemplate);
            if (remappedDefaults == null || remappedDefaults.Length == 0)
            {
                remappedDefaults = new InventoryItemSelectable[] { itemList };
            }
            InventoryItemSelectable[] remappedLeft = RemapSelectables(leftMostSelectables, oldTemplate, newTemplate);
            if (remappedLeft == null || remappedLeft.Length == 0)
            {
                remappedLeft = new InventoryItemSelectable[] { itemList };
            }
            InventoryItemSelectable[] remappedRight = RemapSelectables(rightMostSelectables, oldTemplate, newTemplate);
            if (remappedRight == null || remappedRight.Length == 0)
            {
                remappedRight = new InventoryItemSelectable[] { itemList };
            }

            MgrDefaultSelectablesField?.SetValue(newMgr, remappedDefaults);
            MgrLeftMostSelectablesField?.SetValue(newMgr, remappedLeft);
            MgrRightMostSelectablesField?.SetValue(newMgr, remappedRight);
            MgrNameTextField?.SetValue(newMgr, nameText);
            MgrDescriptionTextField?.SetValue(newMgr, descText);
            MgrDescriptionLayoutField?.SetValue(newMgr, descLayout);
            MgrCursorPrefabField?.SetValue(newMgr, cursorPrefab);
            MgrCursorParentOverrideField?.SetValue(newMgr, cursorParentOverride);

            // Transfer FishingJournalItemManager UI references
            newMgr.notesGroup = notesGroup;
            newMgr.notesText = notesText;
            newMgr.previewSprite = enemySprite;
            newMgr.completionParent = completionParent;

            ExtractCompletionTexts(encounteredObj, out newMgr.caughtCountText, out newMgr._caughtCountFormat, out newMgr.caughtTotalText, out newMgr._caughtTotalFormat);
            ExtractCompletionTexts(completedObj, out newMgr.depositedCountText, out newMgr._depositedCountFormat, out newMgr.depositedTotalText, out newMgr._depositedTotalFormat);
            BindCompletionLabels(completionParent, newMgr);

            // 4. Configure InventoryPane (read-only: clear hasNewPDBool & playerDataTest, set custom icon)
            InventoryPane clonePane = cloneGo.GetComponent<InventoryPane>();
            if (clonePane != null)
            {
                PaneHasNewPdBoolField?.SetValue(clonePane, string.Empty);
                PanePlayerDataTestField?.SetValue(clonePane, new PlayerDataTest());
                PaneAvailabilityProviderField?.SetValue(clonePane, newMgr);
                Sprite customIcon = TabIconGenerator.GetOrCreateIcon(originalJournalPane.ListIcon);
                if (customIcon != null)
                {
                    PaneListIconField?.SetValue(clonePane, customIcon);
                }
            }

            // 5. Configure InventoryPaneInput:
            // Setting paneControl = Inv makes I/Tab close the inventory while M/J/T/Q jump directly to Map/Journal/Tools/Quests!
            InventoryPaneInput paneInput = cloneGo.GetComponent<InventoryPaneInput>();
            if (paneInput != null && PaneInputControlField != null)
            {
                PaneInputControlField.SetValue(paneInput, InventoryPaneList.PaneTypes.Inv);
            }

            return true;
        }

        private static FishingJournalEntryItem ConvertEntryTemplate(JournalEntryItem oldTemplate)
        {
            GameObject templateGo = oldTemplate.gameObject;

            GameObject emptyIcon = EntryEmptyIconField?.GetValue(oldTemplate) as GameObject;
            GameObject standardFrame = EntryStandardFrameField?.GetValue(oldTemplate) as GameObject;
            GameObject completeFrame = EntryCompleteFrameField?.GetValue(oldTemplate) as GameObject;
            SpriteRenderer iconSprite = EntryIconSpriteField?.GetValue(oldTemplate) as SpriteRenderer;
            GameObject newDot = UpdateableNewDotField?.GetValue(oldTemplate) as GameObject;
            object cursorGlow = SelectableCursorGlowField?.GetValue(oldTemplate);
            object navOffset = SelectableNavOffsetField?.GetValue(oldTemplate);
            object nextPages = DirectionalNextPagesField?.GetValue(oldTemplate);

            InventoryItemSelectable[] selectables = oldTemplate.Selectables;
            InventoryItemSelectableDirectional.SelectableList[] fallbacks = oldTemplate.FallbackSelectables;

            UnityEngine.Object.DestroyImmediate(oldTemplate);

            FishingJournalEntryItem newEntry = templateGo.AddComponent<FishingJournalEntryItem>();
            newEntry.emptyIcon = emptyIcon;
            newEntry.standardFrame = standardFrame;
            newEntry.completeFrame = completeFrame;
            newEntry.iconSprite = iconSprite;
            newEntry.Selectables = selectables;
            newEntry.FallbackSelectables = fallbacks;

            if (newDot != null)
            {
                UpdateableNewDotField?.SetValue(newEntry, newDot);
                newDot.SetActive(false);
            }
            if (cursorGlow != null)
            {
                SelectableCursorGlowField?.SetValue(newEntry, cursorGlow);
            }
            if (navOffset != null)
            {
                SelectableNavOffsetField?.SetValue(newEntry, navOffset);
            }
            if (nextPages != null)
            {
                DirectionalNextPagesField?.SetValue(newEntry, nextPages);
            }

            newEntry.RecordTemplateDefaults();
            return newEntry;
        }

        private static InventoryItemSelectable[] RemapSelectables(
            InventoryItemSelectable[] source,
            InventoryItemSelectable oldTemplate,
            InventoryItemSelectable newTemplate)
        {
            if (source == null)
            {
                return null;
            }

            var copy = new InventoryItemSelectable[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i] == oldTemplate ? newTemplate : source[i];
            }
            return copy;
        }

        private static void ExtractCompletionTexts(
            object completionObj,
            out TextMeshPro countText,
            out string initialCountFmt,
            out TextMeshPro totalText,
            out string initialTotalFmt)
        {
            countText = null;
            initialCountFmt = null;
            totalText = null;
            initialTotalFmt = null;
            if (completionObj == null)
            {
                return;
            }

            Type t = completionObj.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            countText = t.GetField("countText", flags)?.GetValue(completionObj) as TextMeshPro;
            initialCountFmt = t.GetField("initialCountText", flags)?.GetValue(completionObj) as string;
            totalText = t.GetField("totalText", flags)?.GetValue(completionObj) as TextMeshPro;
            initialTotalFmt = t.GetField("initialTotalText", flags)?.GetValue(completionObj) as string;
        }

        private static void BindCompletionLabels(GameObject completionParent, FishingJournalItemManager mgr)
        {
            if (completionParent == null)
            {
                return;
            }

            var countSet = new HashSet<TextMeshPro>();
            if (mgr.caughtCountText != null) countSet.Add(mgr.caughtCountText);
            if (mgr.caughtTotalText != null) countSet.Add(mgr.caughtTotalText);
            if (mgr.depositedCountText != null) countSet.Add(mgr.depositedCountText);
            if (mgr.depositedTotalText != null) countSet.Add(mgr.depositedTotalText);

            // Try to find label TextMeshPro sibling under the same parent as each counter first
            mgr.caughtLabelText = FindSiblingLabel(mgr.caughtCountText, countSet);
            mgr.depositedLabelText = FindSiblingLabel(mgr.depositedCountText, countSet);

            // Fallback: pick remaining non-counter TextMeshPro children under completionParent
            if (mgr.caughtLabelText == null || mgr.depositedLabelText == null)
            {
                var remaining = new List<TextMeshPro>();
                foreach (TextMeshPro tmp in completionParent.GetComponentsInChildren<TextMeshPro>(true))
                {
                    if (tmp != null && !countSet.Contains(tmp) && tmp != mgr.caughtLabelText && tmp != mgr.depositedLabelText)
                    {
                        remaining.Add(tmp);
                    }
                }

                if (mgr.caughtLabelText == null && remaining.Count > 0)
                {
                    mgr.caughtLabelText = remaining[0];
                    remaining.RemoveAt(0);
                }

                if (mgr.depositedLabelText == null && remaining.Count > 0)
                {
                    mgr.depositedLabelText = remaining[0];
                }
            }

            // Disable SetTextMeshProGameText on our cloned labels so Hunter's Journal's
            // "Encountered"/"Completed" localized strings never overwrite our Fishing Journal labels.
            DisableGameTextLocalizer(mgr.caughtLabelText);
            DisableGameTextLocalizer(mgr.depositedLabelText);
        }

        private static TextMeshPro FindSiblingLabel(TextMeshPro counterText, HashSet<TextMeshPro> excluded)
        {
            if (counterText == null || counterText.transform.parent == null)
            {
                return null;
            }

            foreach (TextMeshPro tmp in counterText.transform.parent.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (tmp != null && !excluded.Contains(tmp))
                {
                    return tmp;
                }
            }

            return null;
        }

        private static void DisableGameTextLocalizer(TextMeshPro label)
        {
            if (label == null)
            {
                return;
            }

            foreach (SetTextMeshProGameText loc in label.GetComponents<SetTextMeshProGameText>())
            {
                if (loc != null)
                {
                    UnityEngine.Object.DestroyImmediate(loc);
                }
            }
        }

        private static void DumpPaneDiagnostics(InventoryPaneList paneList, GameObject fishingGo)
        {
            try
            {
                Plugin.Log.LogInfo("=== [FishingJournal Debug] Pane Hierarchy ===");
                DumpTransform(fishingGo.transform, 0, 5);

                PlayMakerFSM invControl = PlayMakerFSM.FindFsmOnGameObject(paneList.gameObject, "Inventory Control");
                if (invControl != null)
                {
                    var ctrlStates = new List<string>();
                    foreach (var s in invControl.FsmStates) ctrlStates.Add(s.Name);
                    Plugin.Log.LogInfo($"[FishingJournal Debug] Inventory Control FSM states ({ctrlStates.Count}): [{string.Join(", ", ctrlStates)}]");
                }

                foreach (PlayMakerFSM fsm in fishingGo.GetComponents<PlayMakerFSM>())
                {
                    var stateNames = new List<string>();
                    foreach (var s in fsm.FsmStates)
                    {
                        var evts = new List<string>();
                        foreach (var tr in s.Transitions) evts.Add(tr.EventName + "->" + tr.ToState);
                        stateNames.Add($"{s.Name}({string.Join("|", evts)})");
                    }
                    Plugin.Log.LogInfo($"[FishingJournal Debug] Cloned FSM '{fsm.FsmName}': {string.Join("; ", stateNames)}");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"DumpPaneDiagnostics error: {ex.Message}");
            }
        }

        private static void DumpTransform(Transform t, int depth, int maxDepth)
        {
            string indent = new string(' ', depth * 2);
            var comps = t.GetComponents<Component>();
            var compNames = new List<string>();
            string extra = string.Empty;
            foreach (Component c in comps)
            {
                if (c == null || c is Transform) continue;
                compNames.Add(c.GetType().Name);
                if (c is TextMeshPro tmp)
                {
                    extra += $" TMP='{tmp.text?.Replace("\n", "\\n")}'";
                }
                else if (c is SetTextMeshProGameText loc)
                {
                    extra += $" LOC='{loc.Text.Sheet}/{loc.Text.Key}'";
                }
            }
            Plugin.Log.LogInfo($"{indent}- {t.name} (active={t.gameObject.activeSelf}) [{string.Join(", ", compNames)}]{extra}");

            if (depth >= maxDepth)
            {
                return;
            }

            for (int i = 0; i < t.childCount; i++)
            {
                DumpTransform(t.GetChild(i), depth + 1, maxDepth);
            }
        }
    }
}
