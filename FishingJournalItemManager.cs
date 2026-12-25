using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using GlobalSettings;
using TMProOld;
using TeamCherry.NestedFadeGroup;
using UnityEngine;

namespace SilksongFishingJournal
{
    /// <summary>
    /// Native Silksong Inventory Pane Manager for the Fishing Journal (钓鱼笔记).
    /// Cloned from JournalItemManager's GameObject hierarchy so it uses Silksong's native
    /// grid scrolling, cursor, fonts, animations, sound effects, and keyboard/gamepad navigation.
    /// Strictly read-only: never modifies PlayerData, quests, collectables, or fish spawn tables.
    /// </summary>
    public class FishingJournalItemManager : InventoryItemListManager<FishingJournalEntryItem, Reelbug>, IInventoryPaneAvailabilityProvider
    {
        public enum FilterMode
        {
            All = 0,
            Missing = 1,
            InBag = 2,
            CurrentArea = 3
        }

        private static readonly FieldInfo CurrentPaneTextField = typeof(InventoryPaneList)
            .GetField("currentPaneText", BindingFlags.Instance | BindingFlags.NonPublic);

        public NestedFadeGroupBase notesGroup;
        public TextMeshPro notesText;
        public SpriteRenderer previewSprite;
        public GameObject completionParent;

        public TextMeshPro caughtCountText;
        public TextMeshPro caughtTotalText;
        public TextMeshPro caughtLabelText;

        public TextMeshPro depositedCountText;
        public TextMeshPro depositedTotalText;
        public TextMeshPro depositedLabelText;

        internal string _caughtCountFormat;
        internal string _caughtTotalFormat;
        internal string _depositedCountFormat;
        internal string _depositedTotalFormat;

        private Vector3 _basePreviewScale = Vector3.one;
        private Vector2 _targetPreviewSize = new Vector2(2.6f, 2.2f);
        private bool _recordedPreviewDefaults;

        private float _baseNotesFontSize = -1f;
        private float _baseNotesLineSpacing;

        private FilterMode _filterMode = FilterMode.All;
        private InventoryPaneBase _paneBase;
        private float _filterCooldown;
        private int _lastFilterFrame = -1;

        private int _totalCount;
        private int _caughtCount;
        private int _depositedCount;
        private int _inBagNewSpeciesCount;

        private readonly HashSet<Reelbug> _inRoomSources = new HashSet<Reelbug>();
        private readonly HashSet<Reelbug> _inZoneDefault = new HashSet<Reelbug>();

        public FilterMode CurrentFilter => _filterMode;

        public string GetPaneTitle()
        {
            return LocalizationHelper.PaneTitle(_filterMode);
        }

        public bool IsAvailable()
        {
            return FishingDataHelper.IsFishingJournalUnlocked();
        }

        protected override void Awake()
        {
            _paneBase = GetComponent<InventoryPaneBase>();
            RecordPreviewDefaults();
            CaptureCounterFormats();
            base.Awake();
        }

        private void Update()
        {
            if (_filterCooldown > 0f)
            {
                _filterCooldown -= Time.unscaledDeltaTime;
            }

            if (_paneBase == null || !_paneBase.IsPaneActive || IsActionsBlocked || InventoryPaneInput.IsInputBlocked || CheatManager.IsOpen)
            {
                return;
            }

            if (_filterCooldown > 0f || _lastFilterFrame == Time.frameCount)
            {
                return;
            }

            try
            {
                InputHandler ih = ManagerSingleton<InputHandler>.UnsafeInstance;
                Platform platform = Platform.Current;
                if (ih != null && platform != null && ih.inputActions != null)
                {
                    if (platform.GetMenuAction(ih.inputActions) == Platform.MenuActions.Extra)
                    {
                        CycleFilterMode();
                    }
                }
            }
            catch
            {
                // Ignore transient input errors.
            }
        }

        private void RecordPreviewDefaults()
        {
            if (_recordedPreviewDefaults || previewSprite == null)
            {
                return;
            }

            _recordedPreviewDefaults = true;
            _basePreviewScale = previewSprite.transform.localScale;
            if (previewSprite.sprite != null)
            {
                Vector2 s = previewSprite.sprite.bounds.size;
                float sx = Mathf.Abs(s.x * _basePreviewScale.x);
                float sy = Mathf.Abs(s.y * _basePreviewScale.y);
                if (sx > 0.2f && sy > 0.2f)
                {
                    _targetPreviewSize = new Vector2(sx, sy);
                }
            }
        }

        private void CaptureCounterFormats()
        {
            if (caughtCountText != null && string.IsNullOrEmpty(_caughtCountFormat))
            {
                _caughtCountFormat = caughtCountText.text;
            }
            if (caughtTotalText != null && string.IsNullOrEmpty(_caughtTotalFormat))
            {
                _caughtTotalFormat = caughtTotalText.text;
            }
            if (depositedCountText != null && string.IsNullOrEmpty(_depositedCountFormat))
            {
                _depositedCountFormat = depositedCountText.text;
            }
            if (depositedTotalText != null && string.IsNullOrEmpty(_depositedTotalFormat))
            {
                _depositedTotalFormat = depositedTotalText.text;
            }
        }

        protected override List<Reelbug> GetItems()
        {
            List<Reelbug> all = FishingDataHelper.GetCollectionReelbugs();
            FishingDataHelper.CollectCurrentAreaReelbugs(_inRoomSources, _inZoneDefault);

            _totalCount = all.Count;
            _caughtCount = 0;
            _depositedCount = 0;
            _inBagNewSpeciesCount = 0;

            foreach (Reelbug rb in all)
            {
                var st = FishingDataHelper.GetStatus(rb);
                if (st.IsCaught)
                {
                    _caughtCount++;
                }
                if (st.IsDeposited)
                {
                    _depositedCount++;
                }
                else if (st.InBagAmount > 0)
                {
                    _inBagNewSpeciesCount++;
                }
            }

            List<Reelbug> filtered = ApplyFilter(all, _filterMode);
            if (filtered.Count == 0 && _filterMode != FilterMode.All && all.Count > 0)
            {
                _filterMode = FilterMode.All;
                filtered = all;
                RefreshPaneTitleText();
            }

            if (Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
            {
                Plugin.Log.LogInfo(
                    $"[FishingJournal] GetItems: total={_totalCount}, caught={_caughtCount}, deposited={_depositedCount}, " +
                    $"inBagNew={_inBagNewSpeciesCount}, roomPool={_inRoomSources.Count}, zonePool={_inZoneDefault.Count}, filter={_filterMode}, shown={filtered.Count}");
            }

            return filtered;
        }

        private List<Reelbug> ApplyFilter(List<Reelbug> all, FilterMode mode)
        {
            if (mode == FilterMode.All)
            {
                return all;
            }

            var result = new List<Reelbug>(all.Count);
            foreach (Reelbug rb in all)
            {
                var st = FishingDataHelper.GetStatus(rb);
                switch (mode)
                {
                    case FilterMode.Missing:
                        if (!st.IsCaught)
                        {
                            result.Add(rb);
                        }
                        break;
                    case FilterMode.InBag:
                        if (st.InBagAmount > 0)
                        {
                            result.Add(rb);
                        }
                        break;
                    case FilterMode.CurrentArea:
                        if (_inRoomSources.Contains(rb) || _inZoneDefault.Contains(rb))
                        {
                            result.Add(rb);
                        }
                        break;
                }
            }

            return result;
        }

        protected override List<InventoryItemGrid.GridSection> GetGridSections(List<FishingJournalEntryItem> selectableItems, List<Reelbug> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                selectableItems[i].gameObject.SetActive(true);
                selectableItems[i].Setup(items[i]);
            }

            if (Application.isPlaying)
            {
                UpdateCompletionDisplay();
            }

            return new List<InventoryItemGrid.GridSection>
            {
                new InventoryItemGrid.GridSection
                {
                    Items = selectableItems.Cast<InventoryItemSelectableDirectional>().ToList()
                }
            };
        }

        private void UpdateCompletionDisplay()
        {
            if (completionParent == null)
            {
                return;
            }

            completionParent.SetActive(_totalCount > 0);
            if (_totalCount <= 0)
            {
                return;
            }

            CaptureCounterFormats();

            if (caughtLabelText != null)
            {
                caughtLabelText.text = LocalizationHelper.CaughtLabel();
            }
            if (depositedLabelText != null)
            {
                depositedLabelText.text = LocalizationHelper.DepositedLabel();
            }

            SetFormattedCounter(caughtCountText, _caughtCountFormat, _caughtCount);
            SetFormattedCounter(caughtTotalText, _caughtTotalFormat, _totalCount);
            SetFormattedCounter(depositedCountText, _depositedCountFormat, _depositedCount);
            SetFormattedCounter(depositedTotalText, _depositedTotalFormat, _totalCount);
        }

        private static void SetFormattedCounter(TextMeshPro target, string fmt, int value)
        {
            if (target == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(fmt) && fmt.Contains("{0}"))
            {
                target.text = string.Format(fmt, value);
            }
            else
            {
                target.text = value.ToString();
            }
        }

        public override void SetDisplay(GameObject selectedGameObject)
        {
            base.SetDisplay(selectedGameObject);
            if (notesGroup != null)
            {
                notesGroup.AlphaSelf = 0f;
            }
            if (notesText != null)
            {
                notesText.text = string.Empty;
            }
            if (previewSprite != null)
            {
                previewSprite.sprite = null;
            }
        }

        public override void SetDisplay(InventoryItemSelectable selectable)
        {
            base.SetDisplay(selectable);

            FishingJournalEntryItem entry = selectable as FishingJournalEntryItem;
            if (entry == null || entry.Record == null || entry.Collectable == null)
            {
                return;
            }

            RecordPreviewDefaults();

            Reelbug rb = entry.Record;
            CollectableItemReelbug item = entry.Collectable;
            FishingDataHelper.ReelbugStatus status = entry.Status;

            if (previewSprite != null)
            {
                if (status.IsCaught)
                {
                    Sprite spr = item.GetCollectionIcon();
                    previewSprite.sprite = spr;
                    FishingJournalEntryItem.FitSpriteScale(previewSprite, spr, _basePreviewScale, _targetPreviewSize, 2.2f);
                }
                else
                {
                    previewSprite.sprite = null;
                }
            }

            if (notesText != null)
            {
                string formatted = BuildNotesText(rb, item, status, out int lineCount);
                FitNotesTypography(formatted, lineCount);
                notesText.text = formatted;
            }

            if (notesGroup != null)
            {
                notesGroup.AlphaSelf = status.IsCaught ? 1f : Mathf.Max(0.75f, UI.DisabledUiTextColor.r);
            }
        }

        private void FitNotesTypography(string text, int estimatedLines)
        {
            if (notesText == null)
            {
                return;
            }

            if (_baseNotesFontSize <= 0f)
            {
                _baseNotesFontSize = notesText.fontSize;
                _baseNotesLineSpacing = notesText.lineSpacing;
            }

            // Use a clean secondary font size so notes comfortably stay above "已捕获 / 已提交"
            float targetScale = estimatedLines > 5 ? 0.72f : 0.78f;
            notesText.enableAutoSizing = false;
            notesText.lineSpacing = _baseNotesLineSpacing - 5f;
            notesText.fontSize = _baseNotesFontSize * targetScale;

            // Measure exact available vertical space above completionParent ("已捕获 / 已提交")
            // without touching RectTransform position/size (so VerticalLayoutGroup stays 100% happy).
            if (completionParent == null || !completionParent.activeInHierarchy)
            {
                return;
            }

            RectTransform rt = notesText.rectTransform;
            if (rt == null)
            {
                return;
            }

            float lossyScaleY = Mathf.Abs(rt.lossyScale.y);
            if (lossyScaleY <= 0.0001f)
            {
                return;
            }

            var corners = new Vector3[4];
            float completionTopY = float.MinValue;
            TextMeshPro[] counterTmps = { caughtLabelText, caughtCountText, caughtTotalText, depositedLabelText, depositedCountText, depositedTotalText };
            foreach (TextMeshPro tmp in counterTmps)
            {
                if (tmp == null || !tmp.gameObject.activeInHierarchy)
                {
                    continue;
                }

                RectTransform crt = tmp.rectTransform;
                if (crt != null)
                {
                    crt.GetWorldCorners(corners);
                    if (corners[1].y > completionTopY)
                    {
                        completionTopY = corners[1].y;
                    }
                }
                else if (tmp.transform.position.y > completionTopY)
                {
                    completionTopY = tmp.transform.position.y;
                }
            }

            if (completionTopY == float.MinValue)
            {
                return;
            }

            rt.GetWorldCorners(corners);
            float notesTopY = corners[1].y;
            float availableWorldHeight = (notesTopY - completionTopY) - 0.30f;
            float rectWidth = rt.rect.width;

            if (availableWorldHeight <= 0.5f || rectWidth <= 0.1f)
            {
                return;
            }

            // Iteratively shrink fontSize if TMP preferred rendered height exceeds available gap
            float minFontSize = _baseNotesFontSize * 0.50f;
            for (int iter = 0; iter < 5; iter++)
            {
                Vector2 pref = notesText.GetPreferredValues(text, rectWidth, 0f);
                float renderedWorldHeight = pref.y * lossyScaleY;
                if (renderedWorldHeight <= availableWorldHeight || notesText.fontSize <= minFontSize + 0.01f)
                {
                    break;
                }

                float ratio = Mathf.Clamp(availableWorldHeight / renderedWorldHeight * 0.94f, 0.72f, 0.95f);
                notesText.fontSize = Mathf.Max(minFontSize, notesText.fontSize * ratio);
            }
        }

        private string BuildNotesText(Reelbug rb, CollectableItemReelbug item, FishingDataHelper.ReelbugStatus status, out int estimatedLines)
        {
            var sb = new StringBuilder(256);
            estimatedLines = 0;

            bool hintsUnlocked = FishingDataHelper.AreHintsUnlocked();
            PlayerData pd = PlayerData.instance;
            bool hasLava = pd != null && pd.hasLavaLure;
            bool hasLifeblood = pd != null && pd.HasLocketLure;

            // 1. Status + Current Room/Area badge on ONE clean line (zero missing-glyph symbols)
            string statusStr;
            if (status.IsDeposited)
            {
                statusStr = LocalizationHelper.StatusDeposited(status.InBagAmount);
            }
            else if (status.InBagAmount > 0)
            {
                statusStr = $"<color=#F2D16B>{LocalizationHelper.StatusInBag(status.InBagAmount)}</color>";
            }
            else
            {
                statusStr = LocalizationHelper.StatusUncaught();
            }

            string areaBadge = string.Empty;
            if (Plugin.ShowCurrentAreaIndicator != null && Plugin.ShowCurrentAreaIndicator.Value)
            {
                bool allowAreaHint = status.IsCaught || hintsUnlocked;
                if (allowAreaHint)
                {
                    if (_inRoomSources.Contains(rb))
                    {
                        areaBadge = $"  <color=#9BE7FF>{LocalizationHelper.CurrentRoomTag()}</color>";
                    }
                    else if (_inZoneDefault.Contains(rb))
                    {
                        areaBadge = $"  <color=#B8E6C8>{LocalizationHelper.CurrentZoneTag()}</color>";
                    }
                }
            }

            sb.AppendLine(statusStr + areaBadge);
            estimatedLines++;

            // 2. Lure & Specs (single compact line for caught fish, single lure line for uncaught fish)
            if (status.IsCaught)
            {
                if (Plugin.ShowCaughtDetails == null || Plugin.ShowCaughtDetails.Value)
                {
                    sb.AppendLine(LocalizationHelper.CompactSpecsLine(
                        rb.GetRequiredLureType(),
                        hasLava,
                        hasLifeblood,
                        rb.GetSize(),
                        rb.GetCatchDifficulty(),
                        item.RewardTier));
                    estimatedLines++;

                    // 3. Habitat hint (1-2 lines)
                    string habitat = FishingDataHelper.GetRegionHintText(item, allowEvenIfQuestIncomplete: true);
                    if (!string.IsNullOrWhiteSpace(habitat))
                    {
                        sb.AppendLine(LocalizationHelper.RegionHintLine(habitat));
                        estimatedLines += habitat.Length > 18 ? 2 : 1;
                    }

                    // 4. Optional tool affinity / repulsion (only present on select fish)
                    string aff = FishingDataHelper.FormatToolList(rb.affinityTools);
                    if (!string.IsNullOrEmpty(aff))
                    {
                        sb.AppendLine(LocalizationHelper.AffinityToolsLine(aff));
                        estimatedLines++;
                    }

                    string dis = FishingDataHelper.FormatToolList(rb.disaffinityTools);
                    if (!string.IsNullOrEmpty(dis))
                    {
                        sb.AppendLine(LocalizationHelper.DisaffinityToolsLine(dis));
                        estimatedLines++;
                    }
                }
            }
            else
            {
                if (hintsUnlocked && Plugin.ShowLureRequirementForUncaught != null && Plugin.ShowLureRequirementForUncaught.Value)
                {
                    sb.AppendLine(LocalizationHelper.LureLabel(rb.GetRequiredLureType(), hasLava, hasLifeblood));
                    estimatedLines++;
                }
            }

            // 5. Compact 1-line milestone + filter footer
            string footer = LocalizationHelper.CompactMilestoneFooter(_depositedCount, _totalCount, _inBagNewSpeciesCount, _filterMode);
            if (!string.IsNullOrEmpty(footer))
            {
                sb.Append($"<color=#A8B0B8><size=88%>{footer}</size></color>");
                estimatedLines++;
            }

            return sb.ToString().TrimEnd();
        }

        public override bool ExtraButtonSelected()
        {
            if (IsActionsBlocked || _filterCooldown > 0f || _lastFilterFrame == Time.frameCount)
            {
                return false;
            }

            return CycleFilterMode();
        }

        public bool CycleFilterMode()
        {
            _lastFilterFrame = Time.frameCount;
            _filterCooldown = 0.25f;

            List<Reelbug> all = FishingDataHelper.GetCollectionReelbugs();
            if (all.Count == 0)
            {
                return false;
            }

            FishingDataHelper.CollectCurrentAreaReelbugs(_inRoomSources, _inZoneDefault);

            int modeCount = Enum.GetValues(typeof(FilterMode)).Length;
            FilterMode start = _filterMode;
            for (int step = 1; step <= modeCount; step++)
            {
                FilterMode candidate = (FilterMode)(((int)start + step) % modeCount);
                if (candidate == FilterMode.All || ApplyFilter(all, candidate).Count > 0)
                {
                    if (candidate == start)
                    {
                        return false;
                    }

                    _filterMode = candidate;
                    RefreshPaneTitleText();
                    UpdateList();
                    PlayMoveSound();
                    SetSelected(SelectedActionType.Default);
                    InstantScroll();
                    return true;
                }
            }

            return false;
        }

        private void RefreshPaneTitleText()
        {
            InventoryPaneList paneList = GetComponentInParent<InventoryPaneList>();
            if (paneList == null || CurrentPaneTextField == null)
            {
                return;
            }

            if (CurrentPaneTextField.GetValue(paneList) is TextMeshPro titleText && titleText != null)
            {
                titleText.text = GetPaneTitle();
            }
        }

        public override bool MoveSelectionPage(SelectionDirection direction)
        {
            return false;
        }
    }
}
