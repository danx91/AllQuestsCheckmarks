using AllQuestsCheckmarks.Helpers;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;
using System.Reflection;

namespace AllQuestsCheckmarks.Patches
{
    // An item added, removed or refreshed (stack size, found in raid status) makes the out of raid stash
    // counts stale. Prefixes, because the game's handlers inside these methods can already create item
    // views that ask for counts.

    internal class InventoryAddPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemController), nameof(ItemController.RaiseAddEvent));
        }

        [PatchPrefix]
        static void Prefix()
        {
            StashHelper.MarkInventoryChanged();
        }
    }

    internal class InventoryRemovePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemController), nameof(ItemController.RaiseRemoveEvent));
        }

        [PatchPrefix]
        static void Prefix()
        {
            StashHelper.MarkInventoryChanged();
        }
    }

    internal class InventoryRefreshPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemController), nameof(ItemController.RaiseEvent), [typeof(RefreshItemEventArgs)]);
        }

        [PatchPrefix]
        static void Prefix()
        {
            StashHelper.MarkInventoryChanged();
        }
    }
}
