using SiraUtil.Affinity;
using Synapse.Managers;
using Synapse.Views;
#if LEGATO_BEFORE_MULTIPLAYER
using HMUI;
#endif

namespace Synapse.HarmonyPatches;

internal class AddEventFlowCoordinator : IAffinity
{
    private readonly EventFlowCoordinator _eventFlowCoordinator;
    private readonly MainFlowCoordinator _mainFlowCoordinator;
    private readonly PromoManager _promoManager;

    private AddEventFlowCoordinator(
        MainFlowCoordinator mainFlowCoordinator,
        EventFlowCoordinator eventFlowCoordinator,
        PromoManager promoManager)
    {
        _mainFlowCoordinator = mainFlowCoordinator;
        _eventFlowCoordinator = eventFlowCoordinator;
        _promoManager = promoManager;
    }

    [AffinityPrefix]
    [AffinityPatch(typeof(MainFlowCoordinator), nameof(MainFlowCoordinator.DidActivate))]
#if LEGATO_BEFORE_MULTIPLAYER
    private void DidActivate(FlowCoordinator.ActivationType activationType)
    {
        bool addedToHierarchy = activationType == FlowCoordinator.ActivationType.AddedToHierarchy;
#else
    private void DidActivate(bool addedToHierarchy)
    {
#endif
        if (addedToHierarchy)
        {
            _eventFlowCoordinator.Finished += HandleEventFlowCoordinatorDidFinish;
        }
    }

    [AffinityPrefix]
    [AffinityPatch(typeof(MainFlowCoordinator), nameof(MainFlowCoordinator.DidDeactivate))]
#if LEGATO_BEFORE_MULTIPLAYER
    private void DidDeactivate(FlowCoordinator.DeactivationType deactivationType)
    {
        bool removedFromHierarchy = deactivationType == FlowCoordinator.DeactivationType.RemovedFromHierarchy;
#else
    private void DidDeactivate(bool removedFromHierarchy)
    {
#endif
        if (removedFromHierarchy)
        {
            _eventFlowCoordinator.Finished -= HandleEventFlowCoordinatorDidFinish;
        }
    }

    private void HandleEventFlowCoordinatorDidFinish(EventFlowCoordinator flowCoordinator)
    {
#if LEGATO_BEFORE_MULTIPLAYER
        _mainFlowCoordinator.DismissFlowCoordinator(flowCoordinator, null, false);
#else
        _mainFlowCoordinator.DismissFlowCoordinator(flowCoordinator);
#endif
    }

    [AffinityPrefix]
    [AffinityPatch(typeof(MainFlowCoordinator), nameof(MainFlowCoordinator.HandleMainMenuViewControllerDidFinish))]
    private void HandleMainMenuViewControllerDidFinish(
        MainFlowCoordinator __instance,
        MainMenuViewController.MenuButton subMenuType)
    {
        if ((int)subMenuType == 13 && _promoManager.Active)
        {
#if LEGATO_BEFORE_MULTIPLAYER
            __instance.PresentFlowCoordinator(_eventFlowCoordinator, null, false, false);
#else
            __instance.PresentFlowCoordinator(_eventFlowCoordinator);
#endif
        }
    }
}
