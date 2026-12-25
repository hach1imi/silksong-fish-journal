using System;
using System.Collections.Generic;
using System.Reflection;
using GlobalEnums;
using GlobalSettings;
using TeamCherry.Localization;
using UnityEngine;

namespace SilksongFishingJournal
{
    /// <summary>
    /// Strictly read-only helper for querying Silksong's Reelbug collection, PlayerData progress,
    /// and current-room/zone fishing pools without mutating any game or save state.
    /// </summary>
    internal static class FishingDataHelper
    {
        public struct ReelbugStatus
        {
            public bool IsDeposited;
            public int InBagAmount;
            public bool IsCaught => IsDeposited || InBagAmount > 0;
        }

        private static readonly FieldInfo CollectableRegionField = typeof(CollectableItemReelbug)
            .GetField("region", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ReelbugGroupArrayField = typeof(ReelbugGroup)
            .GetField("reelbugGroup", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ReelbugSourceGroupField = typeof(ReelbugSource)
            .GetField("reelbugGroup", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ReelbugSourcePersistentGroupField = typeof(ReelbugSource)
            .GetField("reelbugGroupPersistent", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ReelbugProbItemField;

        static FishingDataHelper()
        {
            Type probType = typeof(ReelbugGroup).GetNestedType("ReelbugProbability", BindingFlags.NonPublic | BindingFlags.Public);
            if (probType != null)
            {
                ReelbugProbItemField = probType.GetField("Reelbug", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
        }

        public static List<Reelbug> GetCollectionReelbugs()
        {
            var result = new List<Reelbug>(64);
            try
            {
                IReadOnlyCollection<Reelbug> all = Reelbugs.GetAllReelbugs();
                if (all == null)
                {
                    return result;
                }

                foreach (Reelbug reelbug in all)
                {
                    if (reelbug != null && reelbug.ShowInCollection && reelbug.GetCollectibleReelbug() != null)
                    {
                        result.Add(reelbug);
                    }
                }
            }
            catch (Exception ex)
            {
                if (Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log.LogWarning($"GetCollectionReelbugs unavailable yet: {ex.Message}");
                }
            }

            return result;
        }

        public static ReelbugStatus GetStatus(Reelbug reelbug)
        {
            if (reelbug == null)
            {
                return default;
            }

            CollectableItemReelbug item = reelbug.GetCollectibleReelbug();
            if (item == null)
            {
                return default;
            }

            bool isDeposited = false;
            int inBag = 0;

            try
            {
                PlayerData pd = PlayerData.instance;
                if (pd != null && pd.ReelbugsDeposited != null)
                {
                    isDeposited = pd.ReelbugsDeposited.GetData(item.name).IsDeposited;
                }

                // CollectedAmount reads PlayerData.instance.Collectables.GetData(name).Amount (read-only).
                inBag = item.CollectedAmount;
            }
            catch
            {
                // Ignore during early boot before PlayerData is ready.
            }

            return new ReelbugStatus
            {
                IsDeposited = isDeposited,
                InBagAmount = inBag
            };
        }

        public static bool IsInitialFishingQuestComplete()
        {
            try
            {
                PlayerData pd = PlayerData.instance;
                if (pd == null)
                {
                    return false;
                }

                return pd.BayMansionAttendantQuestComplete;
            }
            catch
            {
                return false;
            }
        }

        public static bool AreHintsUnlocked()
        {
            if (Plugin.AlwaysShowRegionHints != null && Plugin.AlwaysShowRegionHints.Value)
            {
                return true;
            }

            return IsInitialFishingQuestComplete();
        }

        public static bool IsFishingJournalUnlocked()
        {
            try
            {
                // Respect bare-inventory story moments identically to vanilla JournalItemManager.
                if (CollectableItemManager.IsInHiddenMode())
                {
                    return false;
                }

                if (Plugin.AlwaysShowFishingTab != null && Plugin.AlwaysShowFishingTab.Value)
                {
                    return true;
                }

                PlayerData pd = PlayerData.instance;
                if (pd == null)
                {
                    return false;
                }

                if (pd.MetBayMansionAttendant
                    || pd.BayMansionAttendantOfferedRodQuest
                    || pd.BayMansionAttendantPutUpBoards
                    || pd.BayMansionAttendantGaveKey
                    || pd.BayMansionAttendantGaveMemento
                    || pd.seenReelbugMsg
                    || pd.DeskPlacedReelbugList
                    || pd.hasLavaLure
                    || pd.HasLocketLure)
                {
                    return true;
                }

                if (IsInitialFishingQuestComplete())
                {
                    return true;
                }

                try
                {
                    FullQuestBase quest = QuestManager.GetQuest("Bay Linecaster");
                    if (quest != null && (quest.IsAccepted || quest.IsCompleted))
                    {
                        return true;
                    }
                }
                catch
                {
                    // QuestManager might not be initialized yet.
                }

                // Check Linecaster item ownership or any carried/deposited Reelbug (read-only).
                CollectableItemManager itemMgr = ManagerSingleton<CollectableItemManager>.UnsafeInstance;
                if (itemMgr != null)
                {
                    ICollection<CollectableItem> allCollectables = itemMgr.GetAllCollectables();
                    if (allCollectables != null)
                    {
                        foreach (CollectableItem col in allCollectables)
                        {
                            if (col is CollectableItemStatesLinecaster linecaster && linecaster.CollectedAmount > 0)
                            {
                                return true;
                            }

                            if (col is CollectableItemReelbug rb)
                            {
                                if (rb.CollectedAmount > 0 || (pd.ReelbugsDeposited != null && pd.ReelbugsDeposited.GetData(rb.name).IsDeposited))
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }

                if (pd.ReelbugsDeposited != null)
                {
                    foreach (string name in pd.ReelbugsDeposited.GetValidNames())
                    {
                        if (pd.ReelbugsDeposited.GetData(name).IsDeposited)
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log.LogWarning($"IsFishingJournalUnlocked check error: {ex.Message}");
                }
            }

            return false;
        }

        public static ReelbugRegion GetRegionDirect(CollectableItemReelbug item)
        {
            if (item == null || CollectableRegionField == null)
            {
                return null;
            }

            return CollectableRegionField.GetValue(item) as ReelbugRegion;
        }

        public static Color GetHintColor(CollectableItemReelbug item, bool hintsUnlocked)
        {
            if (item == null || !hintsUnlocked)
            {
                return Color.white;
            }

            ReelbugRegion region = GetRegionDirect(item);
            return region != null ? region.HintColor : Color.white;
        }

        public static string GetRegionHintText(CollectableItemReelbug item, bool allowEvenIfQuestIncomplete)
        {
            if (item == null)
            {
                return string.Empty;
            }

            if (allowEvenIfQuestIncomplete)
            {
                ReelbugRegion region = GetRegionDirect(item);
                if (region == null || region.HintDescription.IsEmpty)
                {
                    return string.Empty;
                }

                return region.HintDescription.ToString();
            }

            LocalisedString ls = item.HintDescription;
            return ls.IsEmpty ? string.Empty : ls.ToString();
        }

        public static string FormatToolList(List<ToolItemBasic> tools)
        {
            if (tools == null || tools.Count == 0)
            {
                return string.Empty;
            }

            var names = new List<string>(tools.Count);
            for (int i = 0; i < tools.Count; i++)
            {
                ToolItemBasic tool = tools[i];
                if (tool == null)
                {
                    continue;
                }

                string displayName = tool.DisplayName;
                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    names.Add(displayName);
                }
            }

            return string.Join(" / ", names);
        }

        /// <summary>
        /// Purely read-only inspection of current scene ReelbugSources and current MapZone default pool.
        /// Never invokes ReelbugGroup.GetReelbug() or mutates probability arrays.
        /// </summary>
        public static void CollectCurrentAreaReelbugs(HashSet<Reelbug> inRoomSources, HashSet<Reelbug> inZoneDefault)
        {
            inRoomSources.Clear();
            inZoneDefault.Clear();

            try
            {
                MapZone currentZone = MapZone.NONE;
                GameManager gm = GameManager.UnsafeInstance;
                if (gm != null && gm.gameMap != null)
                {
                    currentZone = gm.gameMap.GetCurrentMapZone();
                }

                ReelbugGroup zoneGroup = null;
                if (currentZone != MapZone.NONE)
                {
                    try
                    {
                        zoneGroup = Reelbugs.GetGroupForMapZone(currentZone);
                        ExtractGroupReelbugs(zoneGroup, inZoneDefault);
                    }
                    catch
                    {
                        // Ignore if zone out of range or settings not loaded.
                    }
                }

                ReelbugSource[] sources = UnityEngine.Object.FindObjectsByType<ReelbugSource>(FindObjectsSortMode.None);
                if (sources != null)
                {
                    foreach (ReelbugSource src in sources)
                    {
                        if (src == null || !src.isActiveAndEnabled || !src.CanCatchReelbug)
                        {
                            continue;
                        }

                        ReelbugGroup customGroup = ReelbugSourceGroupField?.GetValue(src) as ReelbugGroup;
                        ReelbugGroup persistentGroup = ReelbugSourcePersistentGroupField?.GetValue(src) as ReelbugGroup;

                        if (persistentGroup != null)
                        {
                            ExtractGroupReelbugs(persistentGroup, inRoomSources);
                        }

                        if (customGroup != null)
                        {
                            ExtractGroupReelbugs(customGroup, inRoomSources);
                        }
                        else if (zoneGroup != null)
                        {
                            // A ReelbugSource with no custom group falls back to the MapZone default group.
                            ExtractGroupReelbugs(zoneGroup, inRoomSources);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log.LogWarning($"CollectCurrentAreaReelbugs error: {ex.Message}");
                }
            }
        }

        private static void ExtractGroupReelbugs(ReelbugGroup group, HashSet<Reelbug> dest)
        {
            if (group == null || ReelbugGroupArrayField == null || ReelbugProbItemField == null)
            {
                return;
            }

            if (!(ReelbugGroupArrayField.GetValue(group) is Array entries))
            {
                return;
            }

            foreach (object entry in entries)
            {
                if (entry == null)
                {
                    continue;
                }

                if (ReelbugProbItemField.GetValue(entry) is Reelbug rb
                    && rb.ShowInCollection
                    && rb.GetCollectibleReelbug() != null)
                {
                    dest.Add(rb);
                }
            }
        }
    }
}
