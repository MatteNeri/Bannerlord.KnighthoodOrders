using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Quests;
using TaleWorlds.CampaignSystem;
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
            AddClassDefinition(typeof(OrderTrainingBatch), 2);
            AddClassDefinition(typeof(OrderQuestData), 3);
            AddClassDefinition(typeof(KnighthoodOrderQuest), 4);
            AddClassDefinition(typeof(ErrantOrderPartyComponent), 5);
            AddClassDefinition(typeof(LocalOutlawPartyComponent), 6);
        }

        protected override void DefineEnumTypes()
        {
            AddEnumDefinition(typeof(OrderRank), 100);
            AddEnumDefinition(typeof(OrderQuestType), 101);
            AddEnumDefinition(typeof(OrderQuestState), 102);
            AddEnumDefinition(typeof(ChapterPatrolState), 103);
        }

        protected override void DefineContainerDefinitions()
        {
            ConstructContainerDefinition(typeof(Dictionary<string, SettlementChapterData>));
            ConstructContainerDefinition(typeof(List<OrderTrainingBatch>));
            ConstructContainerDefinition(typeof(Dictionary<string, int>));
            ConstructContainerDefinition(typeof(Dictionary<string, string>));
            ConstructContainerDefinition(typeof(Dictionary<string, CampaignTime>));
            ConstructContainerDefinition(typeof(Dictionary<string, OrderQuestData>));
            ConstructContainerDefinition(typeof(Dictionary<string, Hero>));
            ConstructContainerDefinition(typeof(Dictionary<string, Clan>));
            ConstructContainerDefinition(typeof(Dictionary<string, List<string>>));
            ConstructContainerDefinition(typeof(Dictionary<string, List<int>>));
            ConstructContainerDefinition(typeof(List<string>));
        }
    }
}
