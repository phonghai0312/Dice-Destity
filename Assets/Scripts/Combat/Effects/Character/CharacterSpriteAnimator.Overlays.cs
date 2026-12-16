using static CharacterEffectSprites;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class CharacterSpriteAnimator
{
    private IEnumerator SpawnSlashArcVFX(Transform target, Color slashColor, bool isDoubleCross, float dirSign)
    {
        if (target == null) yield break;

        GameObject slashGo = CreateVFXOverlayObject(target, "SlashArcVFX", new Vector2(210f, 210f), cachedSlashSprite, slashColor);
        if (slashGo == null) yield break;

        RectTransform rt = slashGo.GetComponent<RectTransform>();
        Image img = slashGo.GetComponent<Image>();
        float baseAngle = dirSign >= 0f ? -35f : 35f;
        rt.localRotation = Quaternion.Euler(0f, 0f, baseAngle);

        GameObject crossGo = null;
        RectTransform crossRt = null;
        Image crossImg = null;
        if (isDoubleCross)
        {
            crossGo = CreateVFXOverlayObject(target, "HeavyCrossSlashVFX", new Vector2(240f, 240f), cachedSlashSprite, new Color(1f, 0.95f, 0.7f, 1f));
            if (crossGo != null)
            {
                crossRt = crossGo.GetComponent<RectTransform>();
                crossImg = crossGo.GetComponent<Image>();
                crossRt.localRotation = Quaternion.Euler(0f, 0f, -baseAngle);
            }
        }

        float dur = isDoubleCross ? 0.26f : 0.18f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (rt != null)
            {
                float s = Mathf.Lerp(0.45f, isDoubleCross ? 1.45f : 1.18f, t);
                rt.localScale = new Vector3(s, s, 1f);
            }
            if (img != null)
            {
                Color c = slashColor;
                c.a = Mathf.Lerp(1f, 0f, t * t);
                img.color = c;
            }
            if (crossRt != null && crossImg != null)
            {
                float s2 = Mathf.Lerp(0.35f, 1.55f, t);
                crossRt.localScale = new Vector3(s2, s2, 1f);
                Color c2 = crossImg.color;
                c2.a = Mathf.Lerp(1f, 0f, t);
                crossImg.color = c2;
            }
            yield return null;
        }

        RemoveAndDestroyVFX(slashGo);
        if (crossGo != null) RemoveAndDestroyVFX(crossGo);
    }

    private IEnumerator SpawnShieldBarrierVFX(Transform holder, Color shieldColor, float facingSign, bool isIronWall)
    {
        if (holder == null) yield break;

        GameObject shieldGo = CreateVFXOverlayObject(holder, "ShieldBarrierVFX", new Vector2(180f, 220f), cachedShieldSprite, shieldColor);
        if (shieldGo == null) yield break;

        RectTransform rt = shieldGo.GetComponent<RectTransform>();
        Image img = shieldGo.GetComponent<Image>();
        rt.anchoredPosition = new Vector2(facingSign * 55f, 5f);

        // Vòng xung kích bảo hộ bên ngoài
        GameObject ringGo = CreateVFXOverlayObject(holder, "ShieldRingVFX", new Vector2(210f, 210f), cachedRingSprite, shieldColor);
        RectTransform ringRt = ringGo != null ? ringGo.GetComponent<RectTransform>() : null;
        Image ringImg = ringGo != null ? ringGo.GetComponent<Image>() : null;

        float dur = isIronWall ? 0.42f : 0.34f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (rt != null)
            {
                float scalePop = t < 0.25f ? Mathf.Lerp(0.5f, 1.15f, t / 0.25f) : Mathf.Lerp(1.15f, 1.0f, (t - 0.25f) / 0.75f);
                rt.localScale = new Vector3(scalePop, scalePop, 1f);
            }
            if (img != null)
            {
                Color c = shieldColor;
                c.a = Mathf.Sin(t * Mathf.PI) * 0.9f;
                img.color = c;
            }
            if (ringRt != null && ringImg != null)
            {
                float rs = Mathf.Lerp(0.6f, 1.55f, t);
                ringRt.localScale = new Vector3(rs, rs, 1f);
                Color rc = shieldColor;
                rc.a = Mathf.Lerp(0.85f, 0f, t);
                ringImg.color = rc;
            }
            yield return null;
        }

        RemoveAndDestroyVFX(shieldGo);
        if (ringGo != null) RemoveAndDestroyVFX(ringGo);
    }

    private IEnumerator SpawnHealOrBuffAuraVFX(Transform holder, Color auraColor)
    {
        if (holder == null) yield break;

        GameObject ring1 = CreateVFXOverlayObject(holder, "AuraRing1", new Vector2(220f, 90f), cachedRingSprite, auraColor);
        GameObject ring2 = CreateVFXOverlayObject(holder, "AuraRing2", new Vector2(180f, 180f), cachedCircleSprite, new Color(auraColor.r, auraColor.g, auraColor.b, 0.35f));

        RectTransform rt1 = ring1 != null ? ring1.GetComponent<RectTransform>() : null;
        Image img1 = ring1 != null ? ring1.GetComponent<Image>() : null;
        RectTransform rt2 = ring2 != null ? ring2.GetComponent<RectTransform>() : null;
        Image img2 = ring2 != null ? ring2.GetComponent<Image>() : null;

        float dur = 0.42f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;

            if (rt1 != null && img1 != null)
            {
                rt1.anchoredPosition = new Vector2(0f, Mathf.Lerp(-95f, 95f, t));
                float s1 = Mathf.Lerp(0.75f, 1.35f, Mathf.Sin(t * Mathf.PI));
                rt1.localScale = new Vector3(s1, s1, 1f);
                Color c1 = auraColor;
                c1.a = Mathf.Lerp(0.95f, 0f, t);
                img1.color = c1;
            }

            if (rt2 != null && img2 != null)
            {
                float s2 = Mathf.Lerp(0.6f, 1.5f, t);
                rt2.localScale = new Vector3(s2, s2, 1f);
                Color c2 = auraColor;
                c2.a = Mathf.Lerp(0.45f, 0f, t);
                img2.color = c2;
            }

            yield return null;
        }

        if (ring1 != null) RemoveAndDestroyVFX(ring1);
        if (ring2 != null) RemoveAndDestroyVFX(ring2);
    }

    private IEnumerator SpawnPoisonBurstVFX(Transform target)
    {
        if (target == null) yield break;

        Color venomColor = new Color(0.68f, 0.25f, 0.95f, 0.9f);
        Color acidColor = new Color(0.45f, 0.95f, 0.35f, 0.85f);

        GameObject splash = CreateVFXOverlayObject(target, "VenomBurstVFX", new Vector2(190f, 190f), cachedRingSprite, venomColor);
        GameObject core = CreateVFXOverlayObject(target, "VenomCoreVFX", new Vector2(140f, 140f), cachedSlashSprite, acidColor);

        RectTransform rt1 = splash != null ? splash.GetComponent<RectTransform>() : null;
        Image img1 = splash != null ? splash.GetComponent<Image>() : null;
        RectTransform rt2 = core != null ? core.GetComponent<RectTransform>() : null;
        Image img2 = core != null ? core.GetComponent<Image>() : null;

        float dur = 0.32f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (rt1 != null && img1 != null)
            {
                float s = Mathf.Lerp(0.4f, 1.45f, t);
                rt1.localScale = new Vector3(s, s, 1f);
                Color c = venomColor;
                c.a = Mathf.Lerp(0.95f, 0f, t);
                img1.color = c;
            }
            if (rt2 != null && img2 != null)
            {
                rt2.localRotation = Quaternion.Euler(0f, 0f, t * 120f);
                float s2 = Mathf.Lerp(0.5f, 1.25f, t);
                rt2.localScale = new Vector3(s2, s2, 1f);
                Color c2 = acidColor;
                c2.a = Mathf.Lerp(0.9f, 0f, t);
                img2.color = c2;
            }
            yield return null;
        }

        if (splash != null) RemoveAndDestroyVFX(splash);
        if (core != null) RemoveAndDestroyVFX(core);
    }

    private IEnumerator SpawnThunderShockVFX(Transform target)
    {
        if (target == null) yield break;

        Color boltColor = new Color(1f, 0.94f, 0.28f, 1f);
        GameObject bolt = CreateVFXOverlayObject(target, "ThunderBoltVFX", new Vector2(90f, 280f), cachedSlashSprite, boltColor);
        GameObject ring = CreateVFXOverlayObject(target, "ShockRingVFX", new Vector2(210f, 210f), cachedRingSprite, new Color(0.55f, 0.9f, 1f, 0.95f));

        RectTransform boltRt = bolt != null ? bolt.GetComponent<RectTransform>() : null;
        Image boltImg = bolt != null ? bolt.GetComponent<Image>() : null;
        if (boltRt != null)
        {
            boltRt.localRotation = Quaternion.Euler(0f, 0f, 75f);
            boltRt.anchoredPosition = new Vector2(0f, 35f);
        }

        RectTransform ringRt = ring != null ? ring.GetComponent<RectTransform>() : null;
        Image ringImg = ring != null ? ring.GetComponent<Image>() : null;

        float dur = 0.28f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (boltRt != null && boltImg != null)
            {
                float flicker = Mathf.Sin(elapsed * 90f) > 0f ? 1f : 0.45f;
                Color c = boltColor;
                c.a = (1f - t) * flicker;
                boltImg.color = c;
            }
            if (ringRt != null && ringImg != null)
            {
                float s = Mathf.Lerp(0.4f, 1.6f, t);
                ringRt.localScale = new Vector3(s, s, 1f);
                Color rc = ringImg.color;
                rc.a = Mathf.Lerp(0.95f, 0f, t);
                ringImg.color = rc;
            }
            yield return null;
        }

        if (bolt != null) RemoveAndDestroyVFX(bolt);
        if (ring != null) RemoveAndDestroyVFX(ring);
    }

    private GameObject CreateVFXOverlayObject(Transform target, string name, Vector2 size, Sprite sprite, Color color)
    {
        Transform parent = target;
        RectTransform targetRt = target as RectTransform;
        if (targetRt == null && target != null)
        {
            targetRt = target.GetComponent<RectTransform>();
        }
        if (targetRt == null) return null;

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Image img = go.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : cachedWhiteSprite;
        img.color = color;
        img.raycastTarget = false;

        activeTempVFX.Add(go);
        return go;
    }

    private void RemoveAndDestroyVFX(GameObject vfxObj)
    {
        if (vfxObj == null) return;
        activeTempVFX.Remove(vfxObj);
        Destroy(vfxObj);
    }
}
