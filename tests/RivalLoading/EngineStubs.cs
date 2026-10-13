// Solo per il test del loader: nessuna simulazione di campagna, AI o save/load.
using System.Collections.Generic;

namespace TaleWorlds.Localization
{
    public sealed class TextObject
    {
        private readonly string _text;
        public TextObject(string text) { _text = text; }
        public override string ToString() => _text;
    }
}

namespace TaleWorlds.Library
{
    public static class Debug
    {
        public static readonly List<string> Messages = new();
        public static void Print(string message) => Messages.Add(message);
    }
    public struct Color { public static Color FromUint(uint value) => new(); }
    public sealed class InformationMessage
    {
        public InformationMessage(string message, Color color) { }
    }
    public static class InformationManager
    {
        public static void DisplayMessage(InformationMessage message) { }
    }
}

namespace TaleWorlds.ModuleManager
{
    public sealed class TestModule
    {
        public string Id { get; set; } = "";
        public string FolderPath { get; set; } = "";
    }
    public static class ModuleHelper
    {
        public static List<TestModule> ActiveModules { get; } = new();
        public static List<TestModule> GetActiveModules() => ActiveModules;
    }
}
