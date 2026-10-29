using TaleWorlds.Localization;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>
    /// Helper centralizzato per la creazione di stringhe e TextObject localizzabili tramite i file XML in ModuleData/Languages.
    /// </summary>
    public static class BkoText
    {
        public static TextObject T(string id, string defaultText, params (string key, object? value)[] variables)
        {
            return T($"{{={id}}}{defaultText}", variables);
        }

        public static TextObject T(string taggedText, params (string key, object? value)[] variables)
        {
            var textObject = new TextObject(taggedText);
            if (variables != null)
            {
                for (int i = 0; i < variables.Length; i++)
                {
                    var (key, value) = variables[i];
                    if (string.IsNullOrEmpty(key)) continue;

                    switch (value)
                    {
                        case TextObject to:
                            textObject.SetTextVariable(key, to);
                            break;
                        case int n:
                            textObject.SetTextVariable(key, n);
                            break;
                        case float f:
                            textObject.SetTextVariable(key, f);
                            break;
                        default:
                            textObject.SetTextVariable(key, value?.ToString() ?? string.Empty);
                            break;
                    }
                }
            }
            return textObject;
        }

        public static string S(string id, string defaultText, params (string key, object? value)[] variables)
        {
            return T(id, defaultText, variables).ToString();
        }

        public static string S(string taggedText, params (string key, object? value)[] variables)
        {
            return T(taggedText, variables).ToString();
        }
    }
}
