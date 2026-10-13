using System;
using System.IO;
using System.Linq;
using System.Xml;
using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.ModuleManager;
using LoaderDebug = TaleWorlds.Library.Debug;

internal static class Program
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Load(params TestModule[] modules)
    {
        ModuleHelper.ActiveModules.Clear();
        ModuleHelper.ActiveModules.AddRange(modules);
        LoaderDebug.Messages.Clear();
        KnighthoodOrderManager.Instance.LoadAllOrders();
    }

    private static TestModule Fixture(string root, string id, string xml)
    {
        string folder = Path.Combine(root, id);
        Directory.CreateDirectory(Path.Combine(folder, "ModuleData"));
        File.WriteAllText(Path.Combine(folder, "ModuleData", "knighthood_orders.xml"), xml);
        return new TestModule { Id = id, FolderPath = folder };
    }

    private static int Main()
    {
        var manager = KnighthoodOrderManager.Instance;
        string root = Path.Combine(AppContext.BaseDirectory, "obj-fixtures-" + Guid.NewGuid().ToString("N"));
        try
        {
            var shipped = new TestModule { Id = "BKO", FolderPath = AppContext.BaseDirectory };
            var naval = new TestModule { Id = "NavalDLC", FolderPath = Path.Combine(root, "NavalDLC") };
            Load(shipped, naval);
            var document = new XmlDocument();
            document.Load(Path.Combine(AppContext.BaseDirectory, "ModuleData", "knighthood_orders.xml"));
            Require(document.SelectNodes("//Rival")!.Count == 30, "Il fixture distribuito deve contenere 30 Rival.");
            Require(manager.Orders.Count == 15, "Devono essere caricati tutti i 15 ordini, inclusi i DLC.");
            Require(manager.Orders.Sum(o => o.RivalOrderIds.Count) == 30, "Il loader non ha caricato tutti i 30 Rival.");
            foreach (XmlElement order in document.SelectNodes("/KnighthoodOrders/KnighthoodOrder")!)
            {
                var loaded = manager.GetOrderById(order.GetAttribute("id"))!;
                foreach (XmlElement rival in order.SelectNodes("RivalOrders/Rival")!)
                    Require(loaded.RivalOrderIds.Contains(rival.GetAttribute("id")), "Rival mancante: " + rival.OuterXml);
            }
            Require(!LoaderDebug.Messages.Any(m => m.Contains("Warning:")), "Warning inatteso nell'XML distribuito.");
            Console.WriteLine("PASS: XML distribuito, 15 ordini e 30/30 Rival caricati, nessun riferimento mancante.");

            Load(shipped);
            Require(manager.Orders.Count == 13 && manager.Orders.Sum(o => o.RivalOrderIds.Count) == 26,
                "Il gate NavalDLC deve preservare i 13 ordini base e i loro 26 Rival.");
            Console.WriteLine("PASS: senza NavalDLC, 13 ordini e 26 Rival.");

            var first = Fixture(root, "first", @"<KnighthoodOrders>
              <KnighthoodOrder id='source'><RivalOrders>
                <Rival id=' target ' penalty='30'/><Rival order_id='TARGET'/>
                <Rival id='target' order_id='wrong'/><Rival id=' ' order_id='target'/>
                <Rival order_id='legacy'/><Rival id='missing'/><Rival/><Rival id=' '/>
              </RivalOrders></KnighthoodOrder></KnighthoodOrders>");
            var second = Fixture(root, "second", @"<KnighthoodOrders><KnighthoodOrder id='target'/><KnighthoodOrder id='legacy'/></KnighthoodOrders>");
            Load(first, second);
            Require(manager.GetOrderById("source")!.RivalOrderIds.SequenceEqual(new[] { "target", "legacy", "missing" }),
                "Canonico, alias, trim, precedenza o deduplicazione errati.");
            Require(LoaderDebug.Messages.Count(m => m.Contains("discordanti")) == 1, "Conflitto non segnalato.");
            Require(LoaderDebug.Messages.Count(m => m.Contains("valido ignorato")) == 2, "ID vuoti non segnalati.");
            Require(LoaderDebug.Messages.Count(m => m.Contains("non presente tra gli ordini caricati")) == 1,
                "La validazione deve segnalare solo il riferimento inesistente, dopo tutti i moduli.");
            Require(LoaderDebug.Messages.Any(m => m.Contains("ordine 'source'") && m.Contains("Rival 'missing'")),
                "Il warning deve identificare origine e riferimento inesistente.");
            Console.WriteLine("PASS: alias order_id, conflitti, ID vuoti, duplicati e riferimenti tra moduli.");
            Console.WriteLine(LoaderDebug.Messages.Single(m => m.Contains("non presente tra gli ordini caricati")));
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL: " + ex.Message);
            return 1;
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}
