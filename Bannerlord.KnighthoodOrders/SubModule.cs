using Bannerlord.KnighthoodOrders.Core.Services;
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
    }
}