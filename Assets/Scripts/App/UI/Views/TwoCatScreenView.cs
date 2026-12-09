using UnityEngine;
using UnityEngine.Localization.Components;

namespace Nyangjari.App
{
    public sealed class TwoCatScreenView : LevelListScreenView, ITwoCatScreenView
    {
        [SerializeField] LocalizeStringEvent header; // "twocat_title": 두 마리 모드 {0}/{1}

        public void SetProgress(int cleared, int total) => header.Format(cleared, total);
    }
}
