using UnityEngine.Localization.Components;

namespace Nyangjari.App
{
    /// <summary>View shortcuts for a LocalizeStringEvent label: string.Format arguments, optionally a new UI-table key, then refresh.</summary>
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
    }
}
