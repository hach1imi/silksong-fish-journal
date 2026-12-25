using TeamCherry.Localization;

namespace SilksongFishingJournal
{
    internal static class LocalizationHelper
    {
        private enum UiLang
        {
            ZhSimplified,
            ZhTraditional,
            Japanese,
            Korean,
            English
        }

        private static UiLang GetUiLang()
        {
            try
            {
                LanguageCode code = Language.CurrentLanguage();
                switch (code)
                {
                    case LanguageCode.ZH:
                    case LanguageCode.ZH_CN:
                    case LanguageCode.ZH_SG:
                        return UiLang.ZhSimplified;
                    case LanguageCode.ZH_TW:
                    case LanguageCode.ZH_HK:
                        return UiLang.ZhTraditional;
                    case LanguageCode.JA:
                        return UiLang.Japanese;
                    case LanguageCode.KO:
                        return UiLang.Korean;
                    default:
                        return UiLang.English;
                }
            }
            catch
            {
                return UiLang.English;
            }
        }

        public static string PaneTitle(FishingJournalItemManager.FilterMode filter)
        {
            string baseTitle = GetUiLang() switch
            {
                UiLang.ZhSimplified => "钓鱼笔记",
                UiLang.ZhTraditional => "釣魚筆記",
                UiLang.Japanese => "釣り手帖",
                UiLang.Korean => "낚시 일지",
                _ => "Fishing Journal"
            };

            if (filter == FishingJournalItemManager.FilterMode.All)
            {
                return baseTitle;
            }

            return GetUiLang() switch
            {
                UiLang.ZhSimplified or UiLang.ZhTraditional or UiLang.Japanese => $"{baseTitle}（{FilterName(filter)}）",
                _ => $"{baseTitle} ({FilterName(filter)})"
            };
        }

        public static string FilterName(FishingJournalItemManager.FilterMode filter)
        {
            return (GetUiLang(), filter) switch
            {
                (UiLang.ZhSimplified, FishingJournalItemManager.FilterMode.All) => "全部",
                (UiLang.ZhSimplified, FishingJournalItemManager.FilterMode.Missing) => "未捕获",
                (UiLang.ZhSimplified, FishingJournalItemManager.FilterMode.InBag) => "背包待提交",
                (UiLang.ZhSimplified, FishingJournalItemManager.FilterMode.CurrentArea) => "当前区域",

                (UiLang.ZhTraditional, FishingJournalItemManager.FilterMode.All) => "全部",
                (UiLang.ZhTraditional, FishingJournalItemManager.FilterMode.Missing) => "未捕獲",
                (UiLang.ZhTraditional, FishingJournalItemManager.FilterMode.InBag) => "背包待提交",
                (UiLang.ZhTraditional, FishingJournalItemManager.FilterMode.CurrentArea) => "當前區域",

                (UiLang.Japanese, FishingJournalItemManager.FilterMode.All) => "すべて",
                (UiLang.Japanese, FishingJournalItemManager.FilterMode.Missing) => "未発見",
                (UiLang.Japanese, FishingJournalItemManager.FilterMode.InBag) => "所持中",
                (UiLang.Japanese, FishingJournalItemManager.FilterMode.CurrentArea) => "現在エリア",

                (UiLang.Korean, FishingJournalItemManager.FilterMode.All) => "전체",
                (UiLang.Korean, FishingJournalItemManager.FilterMode.Missing) => "미포획",
                (UiLang.Korean, FishingJournalItemManager.FilterMode.InBag) => "보유 중",
                (UiLang.Korean, FishingJournalItemManager.FilterMode.CurrentArea) => "현재 구역",

                (_, FishingJournalItemManager.FilterMode.Missing) => "Missing",
                (_, FishingJournalItemManager.FilterMode.InBag) => "In Bag",
                (_, FishingJournalItemManager.FilterMode.CurrentArea) => "Current Area",
                _ => "All"
            };
        }

        public static string CaughtLabel() => GetUiLang() switch
        {
            UiLang.ZhSimplified => "已捕获",
            UiLang.ZhTraditional => "已捕獲",
            UiLang.Japanese => "捕獲済み",
            UiLang.Korean => "포획",
            _ => "Caught"
        };

        public static string DepositedLabel() => GetUiLang() switch
        {
            UiLang.ZhSimplified => "已提交",
            UiLang.ZhTraditional => "已提交",
            UiLang.Japanese => "納品済み",
            UiLang.Korean => "제출",
            _ => "Deposited"
        };

        public static string UnknownName() => "???";

        public static string UncaughtLockedDescription() => GetUiLang() switch
        {
            UiLang.ZhSimplified => "尚未捕获。完成初始垂钓委托（12种）后可解锁栖息地提示。",
            UiLang.ZhTraditional => "尚未捕獲。完成初始垂釣委託（12種）後可解鎖棲息地提示。",
            UiLang.Japanese => "未捕獲。最初の釣り依頼（12種）を達成すると生息地のヒントが解放されます。",
            UiLang.Korean => "아직 포획하지 못했습니다. 초기 낚시 의뢰(12종)를 완료하면 서식지 힌트가 해금됩니다.",
            _ => "Not yet caught. Complete the initial Reeler's Rite wish (12 species) to unlock habitat hints."
        };

        public static string UncaughtNoHintDescription() => GetUiLang() switch
        {
            UiLang.ZhSimplified => "尚未捕获。",
            UiLang.ZhTraditional => "尚未捕獲。",
            UiLang.Japanese => "未捕獲。",
            UiLang.Korean => "아직 포획하지 못했습니다.",
            _ => "Not yet caught."
        };

        public static string StatusDeposited(int inBagAmount)
        {
            return GetUiLang() switch
            {
                UiLang.ZhSimplified => inBagAmount > 0
                    ? $"已提交（背包 +{inBagAmount}）"
                    : "已提交",
                UiLang.ZhTraditional => inBagAmount > 0
                    ? $"已提交（背包 +{inBagAmount}）"
                    : "已提交",
                UiLang.Japanese => inBagAmount > 0
                    ? $"納品済み（所持 +{inBagAmount}）"
                    : "納品済み",
                UiLang.Korean => inBagAmount > 0
                    ? $"제출 완료 (보유 +{inBagAmount})"
                    : "제출 완료",
                _ => inBagAmount > 0
                    ? $"Deposited (+{inBagAmount} in bag)"
                    : "Deposited"
            };
        }

        public static string StatusInBag(int inBagAmount) => GetUiLang() switch
        {
            UiLang.ZhSimplified => $"背包持有 ×{inBagAmount}（待提交）",
            UiLang.ZhTraditional => $"背包持有 ×{inBagAmount}（待提交）",
            UiLang.Japanese => $"所持 ×{inBagAmount}（未納品）",
            UiLang.Korean => $"보유 ×{inBagAmount} (미제출)",
            _ => $"In Bag ×{inBagAmount} (Undeposited)"
        };

        public static string StatusUncaught() => GetUiLang() switch
        {
            UiLang.ZhSimplified => "尚未捕获",
            UiLang.ZhTraditional => "尚未捕獲",
            UiLang.Japanese => "未捕獲",
            UiLang.Korean => "미포획",
            _ => "Not Caught"
        };

        public static string CurrentRoomTag() => GetUiLang() switch
        {
            UiLang.ZhSimplified => "[当前房间可钓]",
            UiLang.ZhTraditional => "[當前房間可釣]",
            UiLang.Japanese => "[現在の部屋で入手可]",
            UiLang.Korean => "[현재 방 출현]",
            _ => "[In This Room]"
        };

        public static string CurrentZoneTag() => GetUiLang() switch
        {
            UiLang.ZhSimplified => "[当前区域可钓]",
            UiLang.ZhTraditional => "[當前區域可釣]",
            UiLang.Japanese => "[現在エリアで入手可]",
            UiLang.Korean => "[현재 구역 출현]",
            _ => "[In This Area]"
        };

        public static string CompactLureName(Reelbug.LureTypes lure, bool hasLavaLure, bool hasLifebloodLure)
        {
            string lureName = (GetUiLang(), lure) switch
            {
                (UiLang.ZhSimplified, Reelbug.LureTypes.Basic) => "基础鱼饵",
                (UiLang.ZhSimplified, Reelbug.LureTypes.Lava) => "熔岩鱼饵",
                (UiLang.ZhSimplified, Reelbug.LureTypes.Lifeblood) => "生命血鱼饵",
                (UiLang.ZhSimplified, _) => "任意鱼饵",

                (UiLang.ZhTraditional, Reelbug.LureTypes.Basic) => "基礎魚餌",
                (UiLang.ZhTraditional, Reelbug.LureTypes.Lava) => "熔岩魚餌",
                (UiLang.ZhTraditional, Reelbug.LureTypes.Lifeblood) => "生命血魚餌",
                (UiLang.ZhTraditional, _) => "任意魚餌",

                (UiLang.Japanese, Reelbug.LureTypes.Basic) => "基本ルアー",
                (UiLang.Japanese, Reelbug.LureTypes.Lava) => "溶岩ルアー",
                (UiLang.Japanese, Reelbug.LureTypes.Lifeblood) => "生命血ルアー",
                (UiLang.Japanese, _) => "任意ルアー",

                (UiLang.Korean, Reelbug.LureTypes.Basic) => "기본 미끼",
                (UiLang.Korean, Reelbug.LureTypes.Lava) => "용암 미끼",
                (UiLang.Korean, Reelbug.LureTypes.Lifeblood) => "생명혈 미끼",
                (UiLang.Korean, _) => "제한 없음",

                (_, Reelbug.LureTypes.Basic) => "Basic Lure",
                (_, Reelbug.LureTypes.Lava) => "Lava Lure",
                (_, Reelbug.LureTypes.Lifeblood) => "Lifeblood Lure",
                _ => "Any Lure"
            };

            bool isLocked = (lure == Reelbug.LureTypes.Lava && !hasLavaLure)
                         || (lure == Reelbug.LureTypes.Lifeblood && !hasLifebloodLure);

            if (isLocked)
            {
                lureName += GetUiLang() switch
                {
                    UiLang.ZhSimplified => "（未解锁）",
                    UiLang.ZhTraditional => "（未解鎖）",
                    UiLang.Japanese => "（未解放）",
                    UiLang.Korean => " (미해금)",
                    _ => " (Locked)"
                };
            }

            return lureName;
        }

        public static string LureLabel(Reelbug.LureTypes lure, bool hasLavaLure, bool hasLifebloodLure)
        {
            string lureName = CompactLureName(lure, hasLavaLure, hasLifebloodLure);
            return GetUiLang() switch
            {
                UiLang.ZhSimplified => $"所需鱼饵：{lureName}",
                UiLang.ZhTraditional => $"所需魚餌：{lureName}",
                UiLang.Japanese => $"必要ルアー：{lureName}",
                UiLang.Korean => $"필요 미끼: {lureName}",
                _ => $"Lure: {lureName}"
            };
        }

        public static string CompactSpecsLine(
            Reelbug.LureTypes lure,
            bool hasLavaLure,
            bool hasLifebloodLure,
            string size,
            string difficulty,
            CollectableItemReelbug.RewardTiers tier)
        {
            string l = CompactLureName(lure, hasLavaLure, hasLifebloodLure);

            string s = (GetUiLang(), size) switch
            {
                (UiLang.ZhSimplified, "Small") => "小型",
                (UiLang.ZhSimplified, "Medium") => "中型",
                (UiLang.ZhSimplified, "Large") => "大型",
                (UiLang.ZhTraditional, "Small") => "小型",
                (UiLang.ZhTraditional, "Medium") => "中型",
                (UiLang.ZhTraditional, "Large") => "大型",
                (UiLang.Japanese, "Small") => "小",
                (UiLang.Japanese, "Medium") => "中",
                (UiLang.Japanese, "Large") => "大",
                (UiLang.Korean, "Small") => "소형",
                (UiLang.Korean, "Medium") => "중형",
                (UiLang.Korean, "Large") => "대형",
                _ => size ?? "-"
            };

            string d = (GetUiLang(), difficulty) switch
            {
                (UiLang.ZhSimplified, "Easy") => "简单",
                (UiLang.ZhSimplified, "Normal") => "普通",
                (UiLang.ZhSimplified, "Hard") => "困难",
                (UiLang.ZhSimplified, "Junk") => "杂物",
                (UiLang.ZhTraditional, "Easy") => "簡單",
                (UiLang.ZhTraditional, "Normal") => "普通",
                (UiLang.ZhTraditional, "Hard") => "困難",
                (UiLang.ZhTraditional, "Junk") => "雜物",
                (UiLang.Japanese, "Easy") => "易",
                (UiLang.Japanese, "Normal") => "普",
                (UiLang.Japanese, "Hard") => "難",
                (UiLang.Japanese, "Junk") => "雑物",
                (UiLang.Korean, "Easy") => "쉬움",
                (UiLang.Korean, "Normal") => "보통",
                (UiLang.Korean, "Hard") => "어려움",
                (UiLang.Korean, "Junk") => "잡동사니",
                _ => difficulty ?? "-"
            };

            string t = (GetUiLang(), tier) switch
            {
                (UiLang.ZhSimplified, CollectableItemReelbug.RewardTiers.Common) => "常见",
                (UiLang.ZhSimplified, CollectableItemReelbug.RewardTiers.Uncommon) => "少见",
                (UiLang.ZhSimplified, CollectableItemReelbug.RewardTiers.Rare) => "稀有",
                (UiLang.ZhTraditional, CollectableItemReelbug.RewardTiers.Common) => "常見",
                (UiLang.ZhTraditional, CollectableItemReelbug.RewardTiers.Uncommon) => "少見",
                (UiLang.ZhTraditional, CollectableItemReelbug.RewardTiers.Rare) => "稀有",
                (UiLang.Japanese, CollectableItemReelbug.RewardTiers.Common) => "一般",
                (UiLang.Japanese, CollectableItemReelbug.RewardTiers.Uncommon) => "希少",
                (UiLang.Japanese, CollectableItemReelbug.RewardTiers.Rare) => "超希少",
                (UiLang.Korean, CollectableItemReelbug.RewardTiers.Common) => "일반",
                (UiLang.Korean, CollectableItemReelbug.RewardTiers.Uncommon) => "고급",
                (UiLang.Korean, CollectableItemReelbug.RewardTiers.Rare) => "희귀",
                _ => tier.ToString()
            };

            return $"{l}  |  {s}  |  {d}  |  {t}";
        }

        public static string RegionHintLine(string hint) => GetUiLang() switch
        {
            UiLang.ZhSimplified => $"栖息：{hint}",
            UiLang.ZhTraditional => $"棲息：{hint}",
            UiLang.Japanese => $"生息：{hint}",
            UiLang.Korean => $"서식지: {hint}",
            _ => $"Habitat: {hint}"
        };

        public static string AffinityToolsLine(string toolNames) => GetUiLang() switch
        {
            UiLang.ZhSimplified => $"吸引工具：{toolNames}",
            UiLang.ZhTraditional => $"吸引工具：{toolNames}",
            UiLang.Japanese => $"引き寄せ：{toolNames}",
            UiLang.Korean => $"유인 도구: {toolNames}",
            _ => $"Attracted by: {toolNames}"
        };

        public static string DisaffinityToolsLine(string toolNames) => GetUiLang() switch
        {
            UiLang.ZhSimplified => $"排斥工具：{toolNames}",
            UiLang.ZhTraditional => $"排斥工具：{toolNames}",
            UiLang.Japanese => $"忌避：{toolNames}",
            UiLang.Korean => $"기피 도구: {toolNames}",
            _ => $"Repelled by: {toolNames}"
        };

        public static string CompactMilestoneFooter(
            int depositedCount,
            int totalCount,
            int inBagNewSpecies,
            FishingJournalItemManager.FilterMode currentFilter)
        {
            string filterPart = GetUiLang() switch
            {
                UiLang.ZhSimplified => $"筛选：{FilterName(currentFilter)}",
                UiLang.ZhTraditional => $"篩選：{FilterName(currentFilter)}",
                UiLang.Japanese => $"表示：{FilterName(currentFilter)}",
                UiLang.Korean => $"필터: {FilterName(currentFilter)}",
                _ => $"Filter: {FilterName(currentFilter)}"
            };

            if (totalCount <= 0)
            {
                return filterPart;
            }

            if (depositedCount >= totalCount)
            {
                string done = GetUiLang() switch
                {
                    UiLang.ZhSimplified => $"全 {totalCount} 种已提交",
                    UiLang.ZhTraditional => $"全 {totalCount} 種已提交",
                    UiLang.Japanese => $"全 {totalCount} 種納品完了",
                    UiLang.Korean => $"전체 {totalCount}종 완료",
                    _ => $"All {totalCount} Deposited"
                };
                return $"{done}  |  {filterPart}";
            }

            int nextTarget;
            string reward;
            if (depositedCount < 12)
            {
                nextTarget = 12;
                reward = GetUiLang() switch
                {
                    UiLang.ZhSimplified => "初始委托",
                    UiLang.ZhTraditional => "初始委託",
                    UiLang.Japanese => "初期依頼",
                    UiLang.Korean => "초기 의뢰",
                    _ => "Reeler's Rite"
                };
            }
            else if (depositedCount < 22)
            {
                nextTarget = 22;
                reward = GetUiLang() switch
                {
                    UiLang.ZhSimplified => "熔岩鱼饵",
                    UiLang.ZhTraditional => "熔岩魚餌",
                    UiLang.Japanese => "溶岩ルアー",
                    UiLang.Korean => "용암 미끼",
                    _ => "Lava Lure"
                };
            }
            else if (depositedCount < 36)
            {
                nextTarget = 36;
                reward = GetUiLang() switch
                {
                    UiLang.ZhSimplified => "生命血鱼饵",
                    UiLang.ZhTraditional => "生命血魚餌",
                    UiLang.Japanese => "生命血ルアー",
                    UiLang.Korean => "생명혈 미끼",
                    _ => "Lifeblood Lure"
                };
            }
            else
            {
                nextTarget = totalCount;
                reward = GetUiLang() switch
                {
                    UiLang.ZhSimplified => "垂钓纪念品",
                    UiLang.ZhTraditional => "垂釣紀念品",
                    UiLang.Japanese => "記念品",
                    UiLang.Korean => "기념품",
                    _ => "Memento"
                };
            }

            string bagNote = inBagNewSpecies > 0
                ? GetUiLang() switch
                {
                    UiLang.ZhSimplified => $"（待提交+{inBagNewSpecies}）",
                    UiLang.ZhTraditional => $"（待提交+{inBagNewSpecies}）",
                    UiLang.Japanese => $"（未納品+{inBagNewSpecies}）",
                    UiLang.Korean => $" (+{inBagNewSpecies})",
                    _ => $" (+{inBagNewSpecies})"
                }
                : string.Empty;

            string goalPart = GetUiLang() switch
            {
                UiLang.ZhSimplified => $"目标：{depositedCount}/{nextTarget} {reward}{bagNote}",
                UiLang.ZhTraditional => $"目標：{depositedCount}/{nextTarget} {reward}{bagNote}",
                UiLang.Japanese => $"目標：{depositedCount}/{nextTarget} {reward}{bagNote}",
                UiLang.Korean => $"목표: {depositedCount}/{nextTarget} {reward}{bagNote}",
                _ => $"Goal: {depositedCount}/{nextTarget} {reward}{bagNote}"
            };

            return $"{goalPart}  |  {filterPart}";
        }
    }
}
