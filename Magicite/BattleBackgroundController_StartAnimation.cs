using HarmonyLib;
using Last.Battle;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Magicite
{
    //a battle background is loaded as a GameObject (BgPrefab) that already holds its Sprite, so the picture itself is
    //never asked for. The game calls StartAnimation each time it has put a background in place, so swap the Sprite there
    [HarmonyPatch(typeof(BattleBackgroundController), nameof(BattleBackgroundController.StartAnimation))]
    public static class BattleBackgroundController_StartAnimation
    {
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static void Postfix(BattleBackgroundController __instance)
        {
            try
            {
                GameObject background = __instance.AccessorBackGround;
                if (background == null) return;
                foreach (SpriteRenderer renderer in background.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.sprite == null) continue;
                    string address = FindAddress(renderer.sprite.name);
                    if (address != null) renderer.sprite = GetSprite(address, renderer.sprite);
                }
            }
            catch (Exception ex)
            {
                EntryPoint.Logger.LogError((object)$"[BattleBackgroundController_StartAnimation]: {ex}");
            }
        }
        private static string FindAddress(string spriteName)
        {
            if (ResourceCreator.OurFiles == null) return null;
            foreach (Il2CppSystem.Collections.Generic.KeyValuePair<string, Il2CppSystem.Collections.Generic.Dictionary<string, string>> group in ResourceCreator.OurFiles)
            {
                //the groups are bg_ff1_01 and so on, the picture has the same name as the Sprite in the prefab
                if (!group.Key.StartsWith("bg_") || !group.Value.ContainsKey(spriteName)) continue;
                string address = group.Value[spriteName];
                if (ResourceCreator.OurFilePaths.ContainsKey(address)) return address;
            }
            return null;
        }
        private static Sprite GetSprite(string address, Sprite original)
        {
            if (sprites.ContainsKey(address)) return sprites[address];
            string filePath = ResourceCreator.OurFilePaths[address];
            UnityEngine.Object asset = ResourceCreator.LoadAsset(filePath, address, Path.GetExtension(filePath), null);
            Sprite sprite = asset.TryCast<Sprite>();
            if (sprite == null)
            {
                //no .spritedata, place it as the original is placed
                Texture2D tex = asset.Cast<Texture2D>();
                Vector2 pivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
                sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, original.pixelsPerUnit);
                sprite.hideFlags = HideFlags.HideAndDontSave;
            }
            sprite.name = original.name;
            sprites.Add(address, sprite);
            return sprite;
        }
    }
}
