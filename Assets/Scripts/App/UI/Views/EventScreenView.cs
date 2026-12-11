using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    public sealed class EventScreenView : LevelListScreenView, IEventScreenView
    {
        public void SetHeader(Sprite bannerSprite, int themeIndex, int days, int cleared, int total)
        {
            stateful.SetImageByRole(ImageRole.Banner, bannerSprite);
            stateful.Label(TextRole.Theme).SetKey("event_theme_" + themeIndex);
            stateful.Label(TextRole.DaysLeft).Format(days);          // "event_days_left": {0}일 남음
            stateful.Label(TextRole.Progress).Format(cleared, total); // "event_progress": {0}/{1}
        }

        public void SetReward(Sprite cat, string catKey)
        {
            stateful.SetImageByRole(ImageRole.RewardCat, cat);
            stateful.Label(TextRole.RewardName).SetKey(catKey); // "cat_27..29"
        }
    }
}
