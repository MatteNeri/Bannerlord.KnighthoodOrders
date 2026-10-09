using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.KnighthoodOrders
{
    public class SubModule : MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
            TroopResolverService.Instance.ClearCache();
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();

            // Auto-discovery e caricamento di tutti gli ordini XML da tutti i moduli attivi
            KnighthoodOrderManager.Instance.LoadAllOrders();
        }

        public override void OnGameInitializationFinished(Game game)
        {
            base.OnGameInitializationFinished(game);

            if (game.GameType is Campaign)
            {
                TroopResolverService.Instance.ClearCache();

                foreach (var order in KnighthoodOrderManager.Instance.Orders)
                {
                    foreach (var troopDef in order.Troops)
                    {
                        var eligible = TroopResolverService.Instance.ResolveEligibleBaseTroops(order, troopDef, null);
                        Debug.Print($"[BKO] Risolte {eligible.Count} truppe base per '{order.Id}' / '{troopDef.Id}':");
                        foreach (var t in eligible)
                        {
                            Debug.Print($"[BKO]    -> {t.StringId} ({t.Name}, Tier {t.Tier})");
                        }
                    }
                }
            }
        }
    }
}