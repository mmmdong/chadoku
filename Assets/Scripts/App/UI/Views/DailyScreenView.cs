using System.Collections.Generic;
using System.Linq;
using R3;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>The month grid is 42 fixed <see cref="DayCellView"/> buttons (6 weeks, Sunday first); no ListView needed.</summary>
    public sealed class DailyScreenView : MonoBehaviour, IDailyScreenView
    {
        [SerializeField] Button backButton, prevButton, nextButton;
        [SerializeField] LocalizeStringEvent month; // "daily_month": {0}년 {1}월
        [SerializeField] DayCellView[] cells = new DayCellView[42];

        public Observable<Unit> BackClicked => backButton.OnClickAsObservable();
        public Observable<Unit> PrevClicked => prevButton.OnClickAsObservable();
        public Observable<Unit> NextClicked => nextButton.OnClickAsObservable();
        public Observable<int> DayClicked => Observable.Merge(cells.Select(c => c.Clicked));

        public void SetMonth(int year, int monthNumber, bool canPrev, bool canNext)
        {
            month.Format(year, monthNumber);
            prevButton.interactable = canPrev;
            nextButton.interactable = canNext;
        }

        public void SetDays(IReadOnlyList<DayCell> days)
        {
            for (var i = 0; i < cells.Length; i++) cells[i].Bind(days[i]);
        }
    }
}
