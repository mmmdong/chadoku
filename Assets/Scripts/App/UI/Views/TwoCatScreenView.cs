namespace Nyangjari.App
{
    public sealed class TwoCatScreenView : LevelListScreenView, ITwoCatScreenView
    {
        public void SetProgress(int cleared, int total) => stateful.Label(TextRole.Title).Format(cleared, total); // "twocat_title": 두 마리 모드 {0}/{1}
    }
}
