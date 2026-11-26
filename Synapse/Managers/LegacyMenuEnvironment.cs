#if LEGATO_BEFORE_MULTIPLAYER
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Synapse.Managers;

internal sealed class LegacyMenuEnvironment : IDisposable
{
    private readonly Dictionary<GameObject, bool> _stockVisibility = [];

    internal event Action<bool>? StockVisibilityChanged;

    internal bool StockVisible { get; private set; } = true;

    public void Dispose() => SetStockVisible(true);

    internal GameObject? FindLogo()
    {
        return FindEnvironment()?.transform.Find("Logo")?.gameObject;
    }

    internal void SetStockVisible(bool visible)
    {
        if (visible == StockVisible)
        {
            return;
        }

        if (visible)
        {
            foreach (var entry in _stockVisibility)
            {
                if (entry.Key != null)
                {
                    entry.Key.SetActive(entry.Value);
                }
            }

            _stockVisibility.Clear();
            StockVisible = true;
            StockVisibilityChanged?.Invoke(true);
            return;
        }

        GameObject? root = FindEnvironment();
        if (root == null)
        {
            return;
        }

        StockVisible = false;
        StockVisibilityChanged?.Invoke(false);
        foreach (Transform child in root.transform)
        {
            switch (child.name)
            {
                case "MenuPlayersPlace":
                    foreach (Transform prop in child)
                    {
                        if (prop.name != "FloorUICollider")
                        {
                            Hide(prop.gameObject);
                        }
                    }

                    break;
                case "SceneDecoratorContext":
                case "BSLightManager":
                case "MenuCoreLighting":
                    break;
                default:
                    Hide(child.gameObject);
                    break;
            }
        }
    }

    private static GameObject? FindEnvironment()
    {
        Scene scene = SceneManager.GetSceneByName("MenuEnvironment");
        return scene.isLoaded ? scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Wrapper") : null;
    }

    private void Hide(GameObject stockObject)
    {
        _stockVisibility[stockObject] = stockObject.activeSelf;
        stockObject.SetActive(false);
    }
}
#endif
