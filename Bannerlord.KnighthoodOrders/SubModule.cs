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
                int count = KnighthoodOrderManager.Instance.Orders.Count;
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] Active! Loaded {count} order(s).",
                    Color.FromUint(0xFF33CC33)));
            }
        }
    }
}