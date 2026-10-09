using System.Collections.Generic;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Core.Data
{
    public class KnighthoodOrderSaveDefiner : SaveableTypeDefiner
    {
        public KnighthoodOrderSaveDefiner() : base(890_450_000)
        {
        }

        protected override void DefineClassTypes()
        {
            AddClassDefinition(typeof(SettlementChapterData), 1);
        }

        protected override void DefineContainerDefinitions()
        {
            ConstructContainerDefinition(typeof(Dictionary<string, SettlementChapterData>));
        }
    }
}
