using UnityEngine;

internal static class CharacterEffectSprites
{
    internal static Sprite cachedWhiteSprite;
    internal static Sprite cachedCircleSprite;
    internal static Sprite cachedRingSprite;
    internal static Sprite cachedSlashSprite;
    internal static Sprite cachedShieldSprite;

    internal static void EnsureProceduralSprites()
    {
        if (cachedWhiteSprite != null) return;

        // 1. White pixel sprite
        Texture2D whiteTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                whiteTex.SetPixel(x, y, Color.white);
        whiteTex.Apply();
        cachedWhiteSprite = Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

        // 2. Soft Glow Circle & Ring Sprites (64x64)
        int res = 64;
        Texture2D circleTex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Texture2D ringTex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Texture2D slashTex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Texture2D shieldTex = new Texture2D(res, res, TextureFormat.RGBA32, false);

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = (x / (float)(res - 1)) * 2f - 1f;
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);

                // Circle glow
                float cAlpha = Mathf.Clamp01(1f - dist);
                cAlpha = cAlpha * cAlpha;
                circleTex.SetPixel(x, y, new Color(1f, 1f, 1f, cAlpha));

                // Ring wave
                float ringAlpha = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.72f) / 0.18f);
                ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, ringAlpha * ringAlpha));

                // Crescent Slash Arc
                float arcDist = Mathf.Abs(ny - (-0.28f * nx * nx + 0.1f));
                float taper = Mathf.Clamp01(1f - Mathf.Abs(nx));
                float slashAlpha = Mathf.Clamp01(1f - arcDist / (0.16f * taper + 0.02f)) * taper;
                slashTex.SetPixel(x, y, new Color(1f, 1f, 1f, slashAlpha));

                // Heater Shield Crest shape
                float shieldWidth = ny > 0f ? 0.68f : Mathf.Lerp(0.05f, 0.68f, (ny + 0.9f) / 0.9f);
                bool insideShield = Mathf.Abs(nx) <= shieldWidth && ny >= -0.88f && ny <= 0.78f;
                float edgeDist = Mathf.Min(shieldWidth - Mathf.Abs(nx), Mathf.Min(0.78f - ny, ny + 0.88f));
                float shAlpha = insideShield ? (edgeDist < 0.12f ? 0.95f : 0.42f) : 0f;
                shieldTex.SetPixel(x, y, new Color(1f, 1f, 1f, shAlpha));
            }
        }

        circleTex.Apply();
        ringTex.Apply();
        slashTex.Apply();
        shieldTex.Apply();

        cachedCircleSprite = Sprite.Create(circleTex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        cachedRingSprite = Sprite.Create(ringTex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        cachedSlashSprite = Sprite.Create(slashTex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        cachedShieldSprite = Sprite.Create(shieldTex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }
}
