namespace UIFramework.Samples
{
    /// <summary>
    /// StatefulComponent roles of ItemDetailPopup.prefab. Plain ints: the package ships no role enums
    /// (the inspector shows them as Unknown in consumer projects).
    /// </summary>
    public static class ItemDetailRoles
    {
        public static class Texts { public const int Name = 1, Quantity = 2; }
        public static class Buttons { public const int Delete = 1, Close = 2; }
        public static class Toggles { public const int Favorite = 1; }
        public static class States { public const int Favorite = 1, NotFavorite = 2; }
    }
}
