using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UnityEngine.Localization.Components;

namespace Nyangjari.App
{
    /// <summary>
    /// The lookup the UIFramework adapter lacks: localized labels are text roles whose TMP carries a LocalizeStringEvent
    /// (Unity Localization fills them; StatefulUI's own localization stays off, LocalizeOnEnable = false).
    /// </summary>
    static class StatefulExtensions
    {
        public static LocalizeStringEvent Label(this StatefulComponent c, TextRole role) =>
            c.GetText(role).TMP.GetComponent<LocalizeStringEvent>();
    }
}
