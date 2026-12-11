using System.Collections.Generic;
using System.Linq;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>The month grid is 42 fixed <see cref="DayCellView"/> buttons (6 weeks, Sunday first); no ListView needed.</summary>
    public sealed class DailyScreenView : MonoBehaviour, IDailyScreenView
    {
        [SerializeField] StatefulComponent stateful;
        [SerializeField] DayCellView[] cells = new DayCellView[42];

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<Unit> PrevClicked => stateful.OnClickAsObservable(ButtonRole.Prev);
        public Observable<Unit> NextClicked => stateful.OnClickAsObservable(ButtonRole.Next);
        public Observable<int> DayClicked => Observable.Merge(cells.Select(c => c.Clicked));

        public void SetMonth(int year, int monthNumber, bool canPrev, bool canNext)
        {
            stateful.Label(TextRole.Month).Format(year, monthNumber); // "daily_month": {0}년 {1}월
            stateful.GetButton(ButtonRole.Prev).Button.interactable = canPrev;
            stateful.GetButton(ButtonRole.Next).Button.interactable = canNext;
        }

        public void SetDays(IReadOnlyList<DayCell> days)
        {
            for (var i = 0; i < cells.Length; i++) cells[i].Bind(days[i]);
        }
    }
}
