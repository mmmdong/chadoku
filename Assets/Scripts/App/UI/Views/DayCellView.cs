using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Nyangjari.Core;

namespace Nyangjari.App
{
    /// <summary>One calendar day: number, stamp, orange ▶ (past, playable) and the today outline; future days are dimmed.</summary>
    public sealed class DayCellView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] TMP_Text number; // "Number_Dyn"
        [SerializeField] GameObject stamp, play, today;

        int date;

        public Observable<int> Clicked => button.OnClickAsObservable().Select(_ => date);

        public void Bind(DayCell day)
        {
            date = day.Date;
            name = day.Date == 0 ? "Day_Empty" : "Day_" + day.Date;
            var shown = day.Date != 0;
            background.enabled = shown;
            number.gameObject.SetActive(shown);
            number.text = day.Day.ToString();
            stamp.SetActive(day.Stamped);
            play.SetActive(shown && !day.Stamped && day.Access == DailyAccess.NeedsGate);
            today.SetActive(day.Today);
            // Future days are dim; a stamped or today cell is full strength.
            var dim = day.Access == DailyAccess.Locked;
            background.color = dim ? new Color(1f, 1f, 1f, .45f) : Color.white;
            background.GetComponent<Outline>().enabled = !dim; // see-through, the outline would show through the cell
            number.color = new Color(.2f, .2f, .28f, dim ? .45f : 1f);
        }
    }
}
