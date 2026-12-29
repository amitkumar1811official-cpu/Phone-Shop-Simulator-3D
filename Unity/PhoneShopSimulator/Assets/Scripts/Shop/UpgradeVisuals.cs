using System;
using UnityEngine;

/// <summary>
/// Phase 5 - shows / hides the world visuals of owned upgrades (LED signboard glow frame,
/// rooftop solar array, showroom AC units, premium display pedestals, home makeover decor).
/// The visual objects are authored by Phase5Setup under the UpgradeVisuals root; this component
/// just toggles each group from ShopState.upgrades and refreshes on upgrade / reset / state change.
/// </summary>
public class UpgradeVisuals : MonoBehaviour
{
    [Serializable]
    public class Binding
    {
        public string id;           // UpgradeCatalog id
        public GameObject root;     // visual group to enable when the upgrade is owned
    }

    public ShopManager manager;
    public Binding[] bindings = new Binding[0];

    bool subscribed;

    void Start()
    {
        if (manager == null) manager = ShopManager.Instance;
        Subscribe();
        Refresh();
    }

    void OnDestroy()
    {
        Unsubscribe();
    }

    void Subscribe()
    {
        if (subscribed || manager == null) return;
        subscribed = true;
        manager.UpgradeChanged += OnUpgradeChanged;
        manager.StateChanged += Refresh;
        manager.SaveReset += Refresh;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (manager != null)
        {
            manager.UpgradeChanged -= OnUpgradeChanged;
            manager.StateChanged -= Refresh;
            manager.SaveReset -= Refresh;
        }
    }

    void OnUpgradeChanged(string id) { Refresh(); }

    public void Refresh()
    {
        if (manager == null) manager = ShopManager.Instance;
        var st = manager != null ? manager.State : null;
        for (int i = 0; i < bindings.Length; i++)
        {
            var b = bindings[i];
            if (b == null || b.root == null) continue;
            bool on = st != null && st.HasUpgrade(b.id);
            if (b.root.activeSelf != on) b.root.SetActive(on);
        }
    }

    public bool IsVisualOn(string id)
    {
        for (int i = 0; i < bindings.Length; i++)
            if (bindings[i] != null && bindings[i].id == id && bindings[i].root != null) return bindings[i].root.activeSelf;
        return false;
    }

    public int ActiveVisualCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < bindings.Length; i++)
                if (bindings[i] != null && bindings[i].root != null && bindings[i].root.activeSelf) n++;
            return n;
        }
    }

    public int BindingCount { get { return bindings.Length; } }

    public string ActiveIds()
    {
        var parts = new System.Collections.Generic.List<string>();
        for (int i = 0; i < bindings.Length; i++)
            if (bindings[i] != null && bindings[i].root != null && bindings[i].root.activeSelf) parts.Add(bindings[i].id);
        return string.Join(",", parts.ToArray());
    }
}
