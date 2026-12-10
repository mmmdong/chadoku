using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;

namespace Nyangjari.App
{
    /// <summary>View shortcuts: a LocalizeStringEvent label's string.Format arguments, optionally a new UI-table key, then refresh; coin counters.</summary>
    static class LocalizeExtensions
    {
        public static void Format(this LocalizeStringEvent label, params object[] args)
        {
            label.StringReference.Arguments = args;
            label.RefreshString();
        }

        public static void SetKey(this LocalizeStringEvent label, string key, params object[] args)
        {
            label.StringReference.Arguments = args;
            label.StringReference.SetReference("UI", key);
            label.RefreshString();
        }

        /// <summary>Writes a coin counter ("1,240"). A value other than the last one shown (<paramref name="shown"/>, -1 = none yet) punches the number.</summary>
        public static void SetCoins(this TMP_Text text, int coins, ref int shown)
        {
            text.text = coins.ToString("N0");
            if (shown >= 0 && coins != shown)
            {
                text.transform.DOKill(true);
                text.transform.DOPunchScale(Vector3.one * .25f, .4f, 6).SetUpdate(true).SetLink(text.gameObject);
            }
            shown = coins;
        }
    }
}
