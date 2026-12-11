using Cysharp.Threading.Tasks;
using Nyangjari.Core;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>One calendar day: number, stamp, orange ▶ (past, playable) and the today outline; future days are dimmed.</summary>
    public sealed class DayCellView : MonoBehaviour
    {
        [SerializeField] StatefulComponent stateful;

        int date;

        public Observable<int> Clicked => stateful.OnClickAsObservable(ButtonRole.Day).Select(_ => date);

        public void Bind(DayCell day)
        {
            date = day.Date;
            name = day.Date == 0 ? "Day_Empty" : "Day_" + day.Date;
            var shown = day.Date != 0;
            // Empty cells hide the card and number; future days are see-through without their outline; the rest are full strength.
            stateful.SetStateAsync(!shown ? StateRole.DayEmpty : day.Access == DailyAccess.Locked ? StateRole.DayLocked : StateRole.DayOpen).Forget();
            stateful.SetTextByRole(TextRole.Number, day.Day);
            stateful.GetObject(ObjectRole.Stamp).Object.SetActive(day.Stamped);
            stateful.GetObject(ObjectRole.PlayMark).Object.SetActive(shown && !day.Stamped && day.Access == DailyAccess.NeedsGate);
            stateful.GetObject(ObjectRole.Today).Object.SetActive(day.Today);
        }
    }
}
