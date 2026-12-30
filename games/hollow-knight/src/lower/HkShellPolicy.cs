using System.Collections.Generic;

namespace HollowKnightPatches.Lower
{
    // Unity-free decisions for the HK lower shell (HKDualScreen.Shell.cs applies
    // them). Host tests compile this file directly.
    public static class HkShellPolicy
    {
        /// <summary>The shell shows unless the companion is off
        /// or gameplay faded the HUD (cutscene, lore tablet). Pause keeps it shown: the
        /// shell itself swaps to the blank panel.</summary>
        public static bool Visible(bool companionOn, bool hudFaded, bool paused)
        {
            return companionOn && !(hudFaded && !paused);
        }

        /// <summary>Idle (pages hidden, logo shown) once out of gameplay for the grace period.
        /// Before the first gameplay frame there is nothing to wait for.</summary>
        public static bool Idle(bool inGame, bool everInGame, float idleSince, float now, float grace)
        {
            if (inGame) return false;
            return !everInGame || now - idleSince >= grace;
        }

        static readonly HashSet<string> HudEffects = new HashSet<string>
        {
            "SoulOrb_fill", "Add Text", "Subtract Text",
            "White Flash", "Flash", "Orb Full", "Burst Anim", "Limiter Burst", "Low Health Light",
        };

        public static bool SizesHud(string name, bool particles)
        {
            return !particles && !HudEffects.Contains(name);
        }

        /// <summary>Where the HUD camera looks, for a fitted HUD extent and the camera's
        /// half height/half width: the HUD's top-left corner sits on the band's top-left
        /// corner, as Silksong anchors its HUD on the first mask. Centring it instead
        /// splits the spare band width on both sides and leaves the HUD floating.</summary>
        public static void HudAnchor(float minX, float maxY, float halfH, float halfW,
                                     out float centerX, out float centerY)
        {
            centerX = minX + halfW;
            centerY = maxY - halfH;
        }

        /// <summary>The live HUD's corner, converted from layout units to bottom-panel
        /// pixels (top-left origin). False when the layout or corner has no size.</summary>
        public static bool HudBand(float layoutW, float layoutH,
                                   float cornerX, float cornerY, float cornerW, float cornerH,
                                   float panelW, float panelH, float pad,
                                   out float x, out float y, out float w, out float h)
        {
            x = y = w = h = 0f;
            if (layoutW <= 0f || layoutH <= 0f || cornerW <= 0f || cornerH <= 0f) return false;
            float sx = panelW / layoutW, sy = panelH / layoutH;
            x = (cornerX + pad) * sx; y = (cornerY + pad) * sy;
            w = System.Math.Max(1f, (cornerW - 2f * pad) * sx); h = System.Math.Max(1f, (cornerH - pad) * sy);
            return true;
        }
    }
}
