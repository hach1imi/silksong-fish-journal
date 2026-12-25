using UnityEngine;

namespace SilksongFishingJournal
{
    /// <summary>
    /// Individual Reelbug grid cell cloned from Silksong's native JournalEntryItem.
    /// Strictly read-only: IsSeen never mutates PlayerData.
    /// Visual states mirror Hunter's Journal:
    ///   - Uncaught: emptyIcon (tinted with official ReelbugRegion.HintColor once hints unlock)
    ///   - Caught in bag (not yet deposited): iconSprite + standardFrame
    ///   - Deposited to Saltservant Scratch: iconSprite + completeFrame
    /// </summary>
    public class FishingJournalEntryItem : InventoryItemUpdateable, InventoryItemListManager<FishingJournalEntryItem, Reelbug>.IMoveNextButton
    {
        public GameObject emptyIcon;
        public GameObject standardFrame;
        public GameObject completeFrame;
        public SpriteRenderer iconSprite;

        public Vector3 baseIconScale = Vector3.one;
        public Vector2 targetIconWorldSize = new Vector2(0.85f, 0.85f);
        public Color baseEmptyColor = Color.white;
        public bool hasRecordedDefaults;

        public Reelbug Record { get; private set; }
        public CollectableItemReelbug Collectable { get; private set; }
        internal FishingDataHelper.ReelbugStatus Status { get; private set; }

        public bool WillSubmitMoveNext => true;

        // Strictly read-only: never write to PlayerData.ReelbugsDeposited or Collectables!
        protected override bool IsSeen
        {
            get => true;
            set { }
        }

        public override string DisplayName
        {
            get
            {
                if (Collectable == null)
                {
                    return string.Empty;
                }

                if (!Status.IsCaught)
                {
                    return LocalizationHelper.UnknownName();
                }

                return Collectable.GetCollectionName();
            }
        }

        public override string Description
        {
            get
            {
                if (Collectable == null)
                {
                    return string.Empty;
                }

                if (Status.IsCaught)
                {
                    return Collectable.GetCollectionDesc(true);
                }

                if (!FishingDataHelper.AreHintsUnlocked())
                {
                    return LocalizationHelper.UncaughtLockedDescription();
                }

                string hint = FishingDataHelper.GetRegionHintText(Collectable, Plugin.AlwaysShowRegionHints.Value);
                return string.IsNullOrWhiteSpace(hint)
                    ? LocalizationHelper.UncaughtNoHintDescription()
                    : hint;
            }
        }

        public void RecordTemplateDefaults()
        {
            if (hasRecordedDefaults)
            {
                return;
            }

            hasRecordedDefaults = true;
            if (iconSprite != null)
            {
                baseIconScale = iconSprite.transform.localScale;
                if (iconSprite.sprite != null)
                {
                    Vector2 sprSize = iconSprite.sprite.bounds.size;
                    float sx = Mathf.Abs(sprSize.x * baseIconScale.x);
                    float sy = Mathf.Abs(sprSize.y * baseIconScale.y);
                    if (sx > 0.1f && sy > 0.1f)
                    {
                        targetIconWorldSize = new Vector2(sx, sy);
                    }
                }
            }

            if (emptyIcon != null)
            {
                SpriteRenderer sr = emptyIcon.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null)
                {
                    baseEmptyColor = sr.color;
                }
            }
        }

        public void Setup(Reelbug reelbug)
        {
            RecordTemplateDefaults();

            Record = reelbug;
            Collectable = reelbug != null ? reelbug.GetCollectibleReelbug() : null;
            Status = FishingDataHelper.GetStatus(reelbug);

            gameObject.name = reelbug != null ? $"Fishing Entry ({reelbug.name})" : "Fishing Entry (null)";

            bool isUncaught = !Status.IsCaught || Collectable == null;
            bool hintsUnlocked = FishingDataHelper.AreHintsUnlocked();

            if (emptyIcon != null)
            {
                emptyIcon.SetActive(isUncaught);
                if (isUncaught)
                {
                    SpriteRenderer sr = emptyIcon.GetComponentInChildren<SpriteRenderer>(true);
                    if (sr != null)
                    {
                        Color tint = FishingDataHelper.GetHintColor(Collectable, hintsUnlocked);
                        sr.color = new Color(tint.r, tint.g, tint.b, baseEmptyColor.a);
                    }
                }
            }

            if (iconSprite != null)
            {
                if (isUncaught)
                {
                    iconSprite.gameObject.SetActive(false);
                }
                else
                {
                    iconSprite.gameObject.SetActive(true);
                    Sprite spr = Collectable.GetCollectionIcon();
                    iconSprite.sprite = spr;
                    FitSpriteScale(iconSprite, spr, baseIconScale, targetIconWorldSize, 1.35f);
                }
            }

            if (completeFrame != null)
            {
                completeFrame.SetActive(!isUncaught && Status.IsDeposited);
            }

            if (standardFrame != null)
            {
                standardFrame.SetActive(!isUncaught && !Status.IsDeposited);
            }

            UpdateDisplay();
        }

        internal static void FitSpriteScale(SpriteRenderer sr, Sprite spr, Vector3 fallbackScale, Vector2 maxLocalBox, float maxMultiplier)
        {
            if (sr == null)
            {
                return;
            }

            if (spr == null)
            {
                sr.transform.localScale = fallbackScale;
                return;
            }

            Vector2 boundsSize = spr.bounds.size;
            if (boundsSize.x <= 0.001f || boundsSize.y <= 0.001f)
            {
                sr.transform.localScale = fallbackScale;
                return;
            }

            float scaleX = maxLocalBox.x / boundsSize.x;
            float scaleY = maxLocalBox.y / boundsSize.y;
            float uniform = Mathf.Min(scaleX, scaleY);
            // Avoid blowing up tiny sprites excessively while preventing overflow outside frames
            float baseMax = Mathf.Max(Mathf.Abs(fallbackScale.x), Mathf.Abs(fallbackScale.y));
            if (baseMax > 0.01f)
            {
                uniform = Mathf.Min(uniform, baseMax * maxMultiplier);
            }

            float signX = fallbackScale.x < 0f ? -1f : 1f;
            float signY = fallbackScale.y < 0f ? -1f : 1f;
            sr.transform.localScale = new Vector3(uniform * signX, uniform * signY, fallbackScale.z);
        }
    }
}
