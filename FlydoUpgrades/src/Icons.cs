using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace FlydoUpgrades
{
    // Tints that the in-world anim controllers get, mirrored into the menu icons and placement ghosts.
    internal static class Tints
    {
        private static readonly string[] GhostSuffixes = { "Preview", "UnderConstruction" };

        private static readonly Dictionary<string, Color32> Buildings = new Dictionary<string, Color32>
        {
            { RefuelStationConfig.ID, RefuelStationConfig.Tint },
            { PowerBankStationConfig.ID, PowerBankStationConfig.Tint },
            { RadboltStationConfig.ID, RadboltStationConfig.Tint },
        };

        private static readonly Dictionary<long, Sprite> Baked = new Dictionary<long, Sprite>();

        public static bool TryGet(Tag prefabTag, out Color32 tint)
        {
            FlydoSpec spec = FlydoSpec.Find(prefabTag);
            if (spec != null)
            {
                tint = spec.Tint;
                return true;
            }
            return Buildings.TryGetValue(prefabTag.Name, out tint);
        }

        public static bool TryGetGhost(GameObject go, out Color32 tint)
        {
            tint = default;
            if (go == null || !go.TryGetComponent(out KPrefabID id))
                return false;
            string name = id.PrefabTag.Name;
            foreach (string suffix in GhostSuffixes)
                if (name.EndsWith(suffix))
                    return Buildings.TryGetValue(name.Substring(0, name.Length - suffix.Length), out tint);
            return false;
        }

        public static Color32 Multiply(Color32 a, Color32 b) =>
            new Color32((byte)(a.r * b.r / 255), (byte)(a.g * b.g / 255), (byte)(a.b * b.b / 255), a.a);

        public static void Set(GameObject go, Color32 tint)
        {
            if (go.TryGetComponent(out KBatchedAnimController anim))
                anim.TintColour = tint;
        }

        public static void TintGhost(GameObject go)
        {
            if (TryGetGhost(go, out Color32 tint) && go.TryGetComponent(out KBatchedAnimController anim))
                anim.TintColour = Multiply(anim.TintColour, tint);
        }

        // The anim texture is not CPU-readable, so the icon region is copied through a render texture.
        public static Sprite Tinted(Sprite source, Color32 tint)
        {
            long key = ((long)source.GetInstanceID() << 32) ^ (uint)(tint.r | tint.g << 8 | tint.b << 16);
            if (Baked.TryGetValue(key, out Sprite cached))
                return cached;
            Sprite result = source;
            RenderTexture previous = RenderTexture.active;
            RenderTexture rt = null;
            try
            {
                Texture2D atlas = source.texture;
                Rect region = source.textureRect;
                int width = (int)region.width;
                int height = (int)region.height;
                rt = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(atlas, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(region.x, region.y, width, height), 0, 0);
                Color32[] pixels = copy.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i].r = (byte)(pixels[i].r * tint.r / 255);
                    pixels[i].g = (byte)(pixels[i].g * tint.g / 255);
                    pixels[i].b = (byte)(pixels[i].b * tint.b / 255);
                }
                copy.SetPixels32(pixels);
                copy.Apply();
                result = Sprite.Create(copy, new Rect(0, 0, width, height), new Vector2(source.pivot.x / width, source.pivot.y / height), source.pixelsPerUnit, 0u, SpriteMeshType.FullRect);
                result.name = source.name + ":tinted";
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("FlydoUpgrades: could not tint icon " + source.name + ": " + e.Message);
            }
            finally
            {
                RenderTexture.active = previous;
                if (rt != null)
                    RenderTexture.ReleaseTemporary(rt);
            }
            Baked[key] = result;
            return result;
        }
    }

    [HarmonyPatch(typeof(Def), nameof(Def.GetUISprite), typeof(object), typeof(string), typeof(bool))]
    internal static class Def_GetUISprite
    {
        // Entity and building prefabs share one anim file between variants, so the tint is applied to the returned icon.
        private static void Postfix(object item, ref Tuple<Sprite, Color> __result)
        {
            Sprite own = StationArt.Icon(item is GameObject building ? building.PrefabID().Name : (item as BuildingDef)?.PrefabID);
            if (own != null && __result != null)
                __result = new Tuple<Sprite, Color>(own, __result.second);
            if (item is GameObject go && __result?.first != null && Tints.TryGet(go.PrefabID(), out Color32 tint))
                __result = new Tuple<Sprite, Color>(Tints.Tinted(__result.first, tint), __result.second);
        }
    }

    [HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.GetUISprite))]
    internal static class BuildingDef_GetUISprite
    {
        private static void Postfix(BuildingDef __instance, ref Sprite __result)
        {
            __result = StationArt.Icon(__instance.PrefabID) ?? __result;
            if (__result != null && Tints.TryGet(__instance.PrefabID, out Color32 tint))
                __result = Tints.Tinted(__result, tint);
        }
    }

    [HarmonyPatch(typeof(BuildTool), "SetColor")]
    internal static class BuildTool_SetColor
    {
        private static void Postfix(GameObject root) => Tints.TintGhost(root);
    }

    [HarmonyPatch(typeof(Constructable), "OnReachableChanged")]
    internal static class Constructable_OnReachableChanged
    {
        private static void Postfix(Constructable __instance) => Tints.TintGhost(__instance.gameObject);
    }
}
