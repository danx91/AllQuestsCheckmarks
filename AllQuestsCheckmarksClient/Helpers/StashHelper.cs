using Comfort.Common;
using EFT;
using EFT.Hideout;
using EFT.InventoryLogic;
using SPT.Reflection.Utils;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ZGFueDkx.ZGCLib.helpers;

namespace AllQuestsCheckmarks.Helpers
{
    class StashHelper
    {
        public static readonly List<MongoID> MoneyIds =
        [
            "5449016a4bdc2d6f028b456f", //Roubles
            "5696686a4bdc2da3298b456a", //Dollars
            "569668774bdc2da2298b4568", //Euros
        ];

        private static readonly Dictionary<MongoID, ItemsCount> _itemsCache = [];

        // Out of raid every item view asks for its count, so showing a grid of 200 items used to walk the
        // whole inventory 200 times in one frame. Every item type is now counted in one walk, and that table
        // answers the rest of the frame unless the inventory changes first (see InventoryChangePatches).
        private static readonly Dictionary<MongoID, ItemsCount> _stashCounts = [];
        private static Inventory? _stashCountsInventory;
        private static int _stashCountsFrame = -1;
        private static bool _stashCountsDirty = true;

        public class ItemsCount
        {
            public int Fir;
            public int NonFir;
            public int Total => Fir + NonFir;
        }

        public static ItemsCount GetItemsInStash(MongoID itemId)
        {
            ItemsCount itemsCount = new();
            Profile profile = ClientAppUtils.GetClientApp().GetClientBackEndSession().Profile;
            IEnumerable<Item> items;

            if (RaidUtils.IsInRaid())
            {
                if (_itemsCache != null && _itemsCache.TryGetValue(itemId, out ItemsCount cached))
                {
                    itemsCount.Fir += cached.Fir;
                    itemsCount.NonFir += cached.NonFir;
                }

                if (!Settings.IncludeRaidItems!.Value)
                {
                    return itemsCount;
                }

                items = profile.Inventory.GetPlayerItems(EPlayerItems.Equipment | EPlayerItems.QuestItems).Where(i => i.TemplateId == itemId);
            }
            else
            {
                return GetStashCount(profile.Inventory, itemId);
            }

            foreach (Item item in items)
            {
                if (item.MarkedAsSpawnedInSession)
                {
                    itemsCount.Fir += item.StackObjectsCount;
                }
                else
                {
                    itemsCount.NonFir += item.StackObjectsCount;
                }
            }

            return itemsCount;
        }

        public static void BuildItemsCache()
        {
            _itemsCache.Clear();

            Profile profile = ClientAppUtils.GetClientApp().GetClientBackEndSession().Profile;
            IEnumerable<Item> itemsToCache = profile.Inventory.GetPlayerItems(EPlayerItems.HideoutStashes);
            IEnumerable<Item>? stashItems = Singleton<HideoutRepresentation>.Instance?.AllStashItems;

            if (stashItems != null)
            {
                itemsToCache = itemsToCache.Concat(stashItems);
            }

            CountItems(itemsToCache, _itemsCache);

            Plugin.LogSource?.LogInfo($"Items cache built. Total items in cache: {_itemsCache.Count}");
        }

        public static void MarkInventoryChanged()
        {
            _stashCountsDirty = true;
        }

        private static ItemsCount GetStashCount(Inventory inventory, MongoID itemId)
        {
            int frame = Time.frameCount;

            if (_stashCountsDirty || frame != _stashCountsFrame || inventory != _stashCountsInventory)
            {
                _stashCounts.Clear();
                CountItems(inventory.GetPlayerItems(), _stashCounts);

                _stashCountsInventory = inventory;
                _stashCountsFrame = frame;
                _stashCountsDirty = false;
            }

            ItemsCount itemsCount = new();

            if (_stashCounts.TryGetValue(itemId, out ItemsCount counted))
            {
                itemsCount.Fir = counted.Fir;
                itemsCount.NonFir = counted.NonFir;
            }

            return itemsCount;
        }

        private static void CountItems(IEnumerable<Item> items, Dictionary<MongoID, ItemsCount> counts)
        {
            foreach (Item item in items)
            {
                if (!counts.TryGetValue(item.TemplateId, out ItemsCount count))
                {
                    count = new();
                    counts.Add(item.TemplateId, count);
                }

                if (item.MarkedAsSpawnedInSession)
                {
                    count.Fir += item.StackObjectsCount;
                }
                else
                {
                    count.NonFir += item.StackObjectsCount;
                }
            }
        }
    }
}
