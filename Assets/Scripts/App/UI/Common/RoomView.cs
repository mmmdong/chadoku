using System.Collections.Generic;
using Nyangjari.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>The cat room: roomBase, 8 furniture slot layers (wallpaper, floor, window, sofa, cattower, rug, plant, lamp) and up to 3 cats. Layers sit at fixed anchors in the prefab.</summary>
    public sealed class RoomView : MonoBehaviour
    {
        [SerializeField] Image roomBase;
        [SerializeField] Image[] slots = new Image[GameConfigAsset.FurnitureSlots];
        [SerializeField] Image[] cats = new Image[3];

        /// <summary>Slot layer images by slot index; a slot with nothing equipped is disabled with a null sprite (wallpaper/floor then show roomBase).</summary>
        public IReadOnlyList<Image> Slots => slots;
        /// <summary>Cat images in Meta.RoomCats order (newest first); unused ones are disabled.</summary>
        public IReadOnlyList<Image> Cats => cats;

        public void Render(SaveData save, GameConfigAsset cfg)
        {
            roomBase.sprite = cfg.roomBase;
            for (var s = 0; s < slots.Length; s++)
            {
                var item = save.equippedFurniture[s];
                slots[s].sprite = item >= 0 ? cfg.furnitureSprites[s * GameConfigAsset.ItemsPerSlot + item] : null;
                slots[s].enabled = item >= 0;
            }
            var room = Meta.RoomCats(save);
            for (var i = 0; i < cats.Length; i++)
            {
                cats[i].enabled = i < room.Count;
                cats[i].sprite = i < room.Count ? cfg.catSprites[room[i]] : null;
            }
        }
    }
}
