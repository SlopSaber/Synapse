using HarmonyLib;
using HMUI;
using UnityEngine;

namespace Synapse.HarmonyPatches;

[HarmonyPatch]
internal class ScrollViewScrollToEnd : MonoBehaviour
{
    private GameObject _target = null!;

    internal void Construct(GameObject target)
    {
        _target = target;
    }

    [HarmonyPostfix]
#if LEGATO_BEFORE_MULTIPLAYER
    [HarmonyPatch(typeof(ScrollView), "RefreshButtonsInteractibility")]
#else
    [HarmonyPatch(typeof(ScrollView), nameof(ScrollView.RefreshButtons))]
#endif
    private static void RefreshScrollToEnd(ScrollView __instance)
    {
        ScrollViewScrollToEnd scrollToEnd = __instance.GetComponent<ScrollViewScrollToEnd>();
        if (scrollToEnd == null)
        {
            return;
        }

#if LEGATO_BEFORE_MULTIPLAYER
        bool canScrollDown = __instance._dstPosY < __instance._contentHeight - __instance._viewport.rect.height - 0.001f;
#else
        bool canScrollDown = __instance._destinationPos < __instance.contentSize - __instance.scrollPageSize - 0.001f;
#endif
        scrollToEnd._target.SetActive(canScrollDown);
    }
}
