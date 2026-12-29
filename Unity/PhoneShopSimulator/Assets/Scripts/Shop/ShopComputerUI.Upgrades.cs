using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>ShopComputerUI (partial) - Phase 5 UPGRADES tab (6 one-time upgrades + audio settings).</summary>
public partial class ShopComputerUI
{
    static readonly Color[] UpgradeAccentColors =
    {
        new Color(0.95f, 0.58f, 0.14f, 1f),   // LED amber
        new Color(0.16f, 0.58f, 0.74f, 1f),   // AC blue
        new Color(0.62f, 0.36f, 0.76f, 1f),   // racks violet
        new Color(0.20f, 0.64f, 0.40f, 1f),   // billing green
        new Color(0.92f, 0.74f, 0.20f, 1f),   // solar yellow
        new Color(0.86f, 0.36f, 0.38f, 1f),   // home coral
    };

    const float UpgradeCardW = 1160f, UpgradeCardH = 112f, UpgradeCardGap = 8f;

    // ================================================================ page construction
    void BuildUpgradesPage(RectTransform page)
    {
        upgradeScroll = MakeScroll("UpgradeScroll", page, 0f, 0f, 1196f, 754f, out upgradeContent);
        upgradeContent.sizeDelta = new Vector2(0f, UpgradeCatalog.Count * (UpgradeCardH + UpgradeCardGap));

        var all = UpgradeCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            var def = all[i];
            float y = i * (UpgradeCardH + UpgradeCardGap);
            string id = def.id;

            var bg = Box("UpgradeCard_" + def.id, upgradeContent, roundSprite, ColPanel, 0f, y, UpgradeCardW, UpgradeCardH, true);
            Color accent = UpgradeAccentColors[((def.accentIndex % UpgradeAccentColors.Length) + UpgradeAccentColors.Length) % UpgradeAccentColors.Length];
            var avatar = Box("Avatar", bg.transform, circleSprite, accent, 14f, 16f, 80f, 80f, false);
            Label("Initials", avatar.transform, 0f, 0f, 80f, 80f, def.initials, 24, Color.white, TextAnchor.MiddleCenter, true);

            Label("Name", bg.transform, 106f, 8f, 600f, 30f, def.name, 24, ColText, TextAnchor.MiddleLeft, true);
            var status = Label("Status", bg.transform, 106f, 38f, 610f, 22f, def.tagline, 15, ColMuted, TextAnchor.MiddleLeft, false);
            Label("Desc", bg.transform, 106f, 62f, 620f, 46f, def.description, 15, ColMuted, TextAnchor.UpperLeft, false, true, 1.0f);

            Box("PerkBox", bg.transform, roundSprite, ColPanelDark, 742f, 12f, 250f, 88f, false);
            Label("PerkLabel", bg.transform, 756f, 16f, 200f, 18f, "EFFECT", 13, ColGreen, TextAnchor.MiddleLeft, true);
            var perk = Label("PerkText", bg.transform, 756f, 36f, 226f, 60f, def.perk, 15, ColText, TextAnchor.UpperLeft, false, true, 1.0f);

            var btn = MakeButton("UpgradeBtn_" + def.id, bg.transform, 1004f, 13f, 146f, 86f, "BUY", 19, ColOrange, Color.white, () => OnBuyUpgrade(id));
            var btnLabel = btn.GetComponentInChildren<Text>(true);

            upgradeCards[def.id] = new UpgradeCardUi
            {
                id = def.id, cardBg = bg, avatar = avatar, statusText = status, perkText = perk, buttonLabel = btnLabel, button = btn,
            };
        }

        // ---------------- right side: audio settings + active upgrade effects
        const float sx = 1212f, sw = 448f;
        Box("UpgradesSideCard", page, roundSprite, ColPanel, sx, 0f, sw, 754f, true);
        Label("SideTitle", page, sx + 24f, 12f, 300f, 30f, "AUDIO & EFFECTS", 19, ColMuted, TextAnchor.MiddleLeft, true);

        // music
        Label("MusicLabel", page, sx + 24f, 54f, 200f, 24f, "MUSIC", 17, ColMuted, TextAnchor.MiddleLeft, true);
        musicValueText = Label("MusicValue", page, sx + 292f, 54f, 132f, 24f, "70%", 20, ColGold, TextAnchor.MiddleRight, true);
        musicMinusButton = MakeButton("MusicMinus", page, sx + 24f, 84f, 64f, 48f, "-", 28, ColPanelDark, ColText, OnMusicMinus);
        musicPlusButton = MakeButton("MusicPlus", page, sx + 96f, 84f, 64f, 48f, "+", 28, ColPanelDark, ColText, OnMusicPlus);
        musicToggleButton = MakeButton("MusicToggle", page, sx + 168f, 84f, 256f, 48f, "MUSIC  ON", 19, ColGreen, Color.white, OnToggleMusic);

        // sfx
        Label("SfxLabel", page, sx + 24f, 150f, 200f, 24f, "SOUND EFFECTS", 17, ColMuted, TextAnchor.MiddleLeft, true);
        sfxValueText = Label("SfxValue", page, sx + 292f, 150f, 132f, 24f, "85%", 20, ColGold, TextAnchor.MiddleRight, true);
        sfxMinusButton = MakeButton("SfxMinus", page, sx + 24f, 180f, 64f, 48f, "-", 28, ColPanelDark, ColText, OnSfxMinus);
        sfxPlusButton = MakeButton("SfxPlus", page, sx + 96f, 180f, 64f, 48f, "+", 28, ColPanelDark, ColText, OnSfxPlus);
        sfxToggleButton = MakeButton("SfxToggle", page, sx + 168f, 180f, 256f, 48f, "SFX  ON", 19, ColGreen, Color.white, OnToggleSfx);

        Box("SideDiv1", page, null, new Color(1f, 1f, 1f, 0.12f), sx + 24f, 246f, sw - 48f, 2f, false);

        Label("EffectsHead", page, sx + 24f, 258f, 220f, 24f, "YOUR UPGRADES", 16, ColMuted, TextAnchor.MiddleLeft, true);
        upgradeCountText = Label("UpgradeCount", page, sx + 248f, 258f, 176f, 24f, "0 / 6 owned", 16, ColGold, TextAnchor.MiddleRight, true);
        upgradeStatsText = Label("UpgradeStats", page, sx + 24f, 290f, sw - 48f, 252f, "", 18, ColText, TextAnchor.UpperLeft, false, false, 1.22f);

        Box("SideDiv2", page, null, new Color(1f, 1f, 1f, 0.12f), sx + 24f, 556f, sw - 48f, 2f, false);
        Label("UpgradesTip", page, sx + 24f, 570f, sw - 48f, 172f,
            "\u2022  Every upgrade is a one-time purchase and is saved with your shop.\n" +
            "\u2022  The UPGRADES tab is also on the home computer in your study.\n" +
            "\u2022  Sleep in your bedroom to start the next day at 08:00.\n" +
            "\u2022  Music & sound settings are saved too.",
            16, ColMuted, TextAnchor.UpperLeft, false, true, 1.08f);
    }

    // ================================================================ refresh
    void RefreshUpgrades()
    {
        if (manager == null || manager.State == null) return;
        var st = manager.State;
        var all = UpgradeCatalog.All;
        int ownedCount = 0;
        for (int i = 0; i < all.Length; i++)
        {
            var def = all[i];
            UpgradeCardUi c;
            if (!upgradeCards.TryGetValue(def.id, out c) || c == null) continue;
            bool owned = st.HasUpgrade(def.id);
            if (owned) ownedCount++;
            bool affordable = st.cash >= def.cost;
            if (c.cardBg != null) c.cardBg.color = owned ? new Color(0.070f, 0.130f, 0.150f, 1f) : ColPanel;
            if (c.statusText != null)
            {
                c.statusText.text = owned ? ("OWNED  \u2022  " + def.tagline).ToUpperInvariant() : def.tagline.ToUpperInvariant();
                c.statusText.color = owned ? ColOkText : ColMuted;
            }
            if (c.avatar != null) c.avatar.color = owned ? ColGreen : UpgradeAccentColors[((def.accentIndex % UpgradeAccentColors.Length) + UpgradeAccentColors.Length) % UpgradeAccentColors.Length];
            if (c.button != null)
            {
                c.button.interactable = !owned;
                var img = c.button.targetGraphic as Image;
                if (img != null) img.color = owned ? ColGreen : (affordable ? ColOrange : ColPanelDark);
            }
            if (c.buttonLabel != null)
            {
                c.buttonLabel.text = owned ? "OWNED" : ("BUY\n" + Money.Format(def.cost));
                c.buttonLabel.fontSize = owned ? 21 : 19;
                c.buttonLabel.color = owned ? Color.white : (affordable ? Color.white : ColMuted);
            }
        }
        if (upgradeCountText != null) upgradeCountText.text = ownedCount + " / " + all.Length + " owned";

        float sp = UpgradeCatalog.SpawnIntervalMult(st);
        float pa = UpgradeCatalog.PatienceMult(st);
        float ac = UpgradeCatalog.AccessoryAttachMult(st);
        int bonus = UpgradeCatalog.BargainAskReduction(st);
        int maxDisc = UpgradeCatalog.MaxDiscountPct(st);
        int exp = st.EffectiveDailyExpense;
        if (upgradeStatsText != null)
        {
            upgradeStatsText.text =
                "Walk-in spawn interval:  " + (sp < 0.999f ? ("x" + sp.ToString("0.00") + "  (-15%)") : "normal") + "\n" +
                "Shopper patience:  " + (pa > 1.001f ? ("x" + pa.ToString("0.00") + "  (+25%)") : "normal") + "\n" +
                "Accessory add-ons:  " + (ac > 1.001f ? ("x" + ac.ToString("0.00") + "  (+15%)") : "normal") + "\n" +
                "Opening discount ask:  " + (bonus > 0 ? ("-" + bonus + " pts") : "normal") + "\n" +
                "Max bill discount:  " + maxDisc + "%\n" +
                "Daily expense:  " + Money.Format(exp) + " / day" + (exp < ShopCatalog.DailyExpense ? "  (solar)" : "") + "\n" +
                "Cash in hand:  " + Money.Format(st.cash);
        }
        RefreshAudioSettings();
    }

    void RefreshAudioSettings()
    {
        if (manager == null || manager.State == null) return;
        var st = manager.State;
        int mv = Mathf.RoundToInt(st.musicVolume * 100f);
        int sv = Mathf.RoundToInt(st.sfxVolume * 100f);
        if (musicValueText != null) { musicValueText.text = mv + "%" + (st.musicOn ? "" : "  OFF"); musicValueText.color = st.musicOn ? ColGold : ColMuted; }
        if (sfxValueText != null) { sfxValueText.text = sv + "%" + (st.sfxOn ? "" : "  OFF"); sfxValueText.color = st.sfxOn ? ColGold : ColMuted; }
        StyleAudioToggle(musicToggleButton, "MUSIC", st.musicOn);
        StyleAudioToggle(sfxToggleButton, "SFX", st.sfxOn);
    }

    void StyleAudioToggle(Button b, string label, bool on)
    {
        if (b == null) return;
        var img = b.targetGraphic as Image;
        if (img != null) img.color = on ? ColGreen : ColPanelDark;
        var t = b.GetComponentInChildren<Text>(true);
        if (t != null) { t.text = label + (on ? "  ON" : "  OFF"); t.color = on ? Color.white : ColMuted; t.fontSize = 19; }
    }

    // ================================================================ actions
    public void OnBuyUpgrade(string id)
    {
        var def = UpgradeCatalog.Find(id);
        if (def == null || manager == null) return;
        string err;
        if (manager.BuyUpgrade(id, out err))
        {
            SetMessage(def.name + " installed  \u2022  " + def.perk.Replace("  \u2022  ", ", "), false);
            RefreshAll();
        }
        else
        {
            SetMessage(err, true);
        }
    }

    void SaveAudioSettings()
    {
        if (manager != null) manager.SaveNow();
        if (AudioDirector.Instance != null) AudioDirector.Instance.RefreshSettings();
        RefreshAudioSettings();
    }

    public void OnMusicMinus() { StepMusic(-0.1f); }
    public void OnMusicPlus() { StepMusic(0.1f); }
    void StepMusic(float delta)
    {
        if (manager == null || manager.State == null) return;
        var st = manager.State;
        st.musicVolume = Mathf.Clamp01(Mathf.Round((st.musicVolume + delta) * 10f) / 10f);
        SaveAudioSettings();
        SetMessage("Music volume " + Mathf.RoundToInt(st.musicVolume * 100f) + "%", false);
    }

    public void OnToggleMusic()
    {
        if (manager == null || manager.State == null) return;
        manager.State.musicOn = !manager.State.musicOn;
        SaveAudioSettings();
        SetMessage(manager.State.musicOn ? "Music ON" : "Music OFF", false);
    }

    public void OnSfxMinus() { StepSfx(-0.1f); }
    public void OnSfxPlus() { StepSfx(0.1f); }
    void StepSfx(float delta)
    {
        if (manager == null || manager.State == null) return;
        var st = manager.State;
        st.sfxVolume = Mathf.Clamp01(Mathf.Round((st.sfxVolume + delta) * 10f) / 10f);
        SaveAudioSettings();
        SetMessage("Sound effects volume " + Mathf.RoundToInt(st.sfxVolume * 100f) + "%", false);
    }

    public void OnToggleSfx()
    {
        if (manager == null || manager.State == null) return;
        manager.State.sfxOn = !manager.State.sfxOn;
        SaveAudioSettings();
        SetMessage(manager.State.sfxOn ? "Sound effects ON" : "Sound effects OFF", false);
    }
}
