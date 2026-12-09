using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class EventScreenView : LevelListScreenView, IEventScreenView
    {
        [SerializeField] Image banner, rewardCat;
        [SerializeField] LocalizeStringEvent theme;      // "event_theme_0..2"
        [SerializeField] LocalizeStringEvent daysLeft;   // "event_days_left": {0}일 남음
        [SerializeField] LocalizeStringEvent progress;   // "event_progress": {0}/{1}
        [SerializeField] LocalizeStringEvent rewardName; // "cat_27..29"

        public void SetHeader(Sprite bannerSprite, int themeIndex, int days, int cleared, int total)
        {
            banner.sprite = bannerSprite;
            theme.SetKey("event_theme_" + themeIndex);
            daysLeft.Format(days);
            progress.Format(cleared, total);
        }

        public void SetReward(Sprite cat, string catKey)
        {
            rewardCat.sprite = cat;
            rewardName.SetKey(catKey);
        }
    }
}
