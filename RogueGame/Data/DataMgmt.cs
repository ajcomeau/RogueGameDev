using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Collections.Immutable;

namespace RogueCSharp.Data
{
    internal class DataMgmt
    {
        RogueContext rcData = new RogueContext();

        public ImmutableList<Models.Monster> GetMonsterList()
        {
            rcData.Monsters.Load();
            ImmutableList<Models.Monster> MonsterList = rcData.Monsters.Local.ToImmutableList();

            return MonsterList;
        }

        public ImmutableList<Models.Inventory> GetInventoryList()
        {

            rcData.Inventories.Load();
            ImmutableList<Models.Inventory> InventoryList = rcData.Inventories.Local.ToImmutableList();

            return InventoryList;
        }


    }
}
