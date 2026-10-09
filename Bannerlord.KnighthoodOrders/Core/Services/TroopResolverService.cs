using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public class TroopResolverService
    {
        private static TroopResolverService? _instance;
        public static TroopResolverService Instance => _instance ??= new TroopResolverService();

        // Cache per evitare di riattraversare gli alberi ad ogni interrogazione
        private readonly Dictionary<(string cultureId, TroopTreeType tree, TroopFormationType formation), List<CharacterObject>> _cache = new();

        public void ClearCache()
        {
            _cache.Clear();
        }

        /// <summary>
        /// Risolve tutte le truppe base idonee alla conversione per una specifica definizione di truppa dell'ordine in un dato feudo.
        /// </summary>
        public List<CharacterObject> ResolveEligibleBaseTroops(KnighthoodOrder order, OrderTroopDefinition troopDef, Settlement? settlement)
        {
            var results = new List<CharacterObject>();
            var culturesToScan = new HashSet<CultureObject>();

            var orderCulture = GetCulture(order.CultureId);
            var clanCulture = settlement?.OwnerClan?.Culture;
            var settlementCulture = settlement?.Culture;

            switch (troopDef.CultureSource)
            {
                case CultureSourceType.Clan:
                    if (clanCulture != null) culturesToScan.Add(clanCulture);
                    break;

                case CultureSourceType.Order:
                    if (orderCulture != null) culturesToScan.Add(orderCulture);
                    break;

                case CultureSourceType.Settlement:
                    if (settlementCulture != null) culturesToScan.Add(settlementCulture);
                    break;

                case CultureSourceType.ClanOrOrder:
                default:
                    if (clanCulture != null) culturesToScan.Add(clanCulture);
                    if (orderCulture != null) culturesToScan.Add(orderCulture);
                    break;
            }

            // Se per qualsiasi motivo nessuna cultura è stata trovata, usiamo l'ordine o il feudo come sicurezza
            if (culturesToScan.Count == 0)
            {
                if (orderCulture != null) culturesToScan.Add(orderCulture);
                else if (settlementCulture != null) culturesToScan.Add(settlementCulture);
            }

            foreach (var culture in culturesToScan)
            {
                var resolved = ResolveBaseTroops(culture, troopDef.BaseTree, troopDef.BaseFormation);
                foreach (var troop in resolved)
                {
                    if (!results.Contains(troop))
                    {
                        results.Add(troop);
                    }
                }
            }

            // Fallback statico: se la risoluzione dinamica non ha trovato truppe e c'è un fallback esplicito
            if (results.Count == 0 && !string.IsNullOrEmpty(troopDef.FallbackBaseTroopId))
            {
                var fallbackTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(troopDef.FallbackBaseTroopId);
                if (fallbackTroop != null)
                {
                    results.Add(fallbackTroop);
                    Debug.Print($"[BKO] Usato fallback statico '{troopDef.FallbackBaseTroopId}' per la truppa '{troopDef.Id}'.");
                }
            }

            return results;
        }

        /// <summary>
        /// Naviga l'albero della cultura partendo dalla radice corretta (BasicTroop o EliteBasicTroop)
        /// e individua tutte le truppe terminali con il Tier più alto che corrispondono alla formazione richiesta.
        /// </summary>
        public List<CharacterObject> ResolveBaseTroops(CultureObject? culture, TroopTreeType treeType, TroopFormationType formationType)
        {
            if (culture == null) return new List<CharacterObject>();

            var cacheKey = (culture.StringId, treeType, formationType);
            if (_cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var root = treeType == TroopTreeType.Regular ? culture.BasicTroop : culture.EliteBasicTroop;
            if (root == null)
            {
                Debug.Print($"[BKO] Radice albero truppe non trovata per cultura '{culture.StringId}' (Tipo: {treeType}).");
                return new List<CharacterObject>();
            }

            // Attraversamento BFS dell'albero di upgrade
            var visited = new HashSet<CharacterObject>();
            var queue = new Queue<CharacterObject>();
            var matchingCandidates = new List<CharacterObject>();
            int highestMatchingTier = -1;

            queue.Enqueue(root);
            visited.Add(root);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                if (MatchesFormation(current, formationType))
                {
                    if (current.Tier > highestMatchingTier)
                    {
                        highestMatchingTier = current.Tier;
                        matchingCandidates.Clear();
                        matchingCandidates.Add(current);
                    }
                    else if (current.Tier == highestMatchingTier)
                    {
                        matchingCandidates.Add(current);
                    }
                }

                if (current.UpgradeTargets != null)
                {
                    foreach (var target in current.UpgradeTargets)
                    {
                        if (target != null && visited.Add(target))
                        {
                            queue.Enqueue(target);
                        }
                    }
                }
            }

            Debug.Print($"[BKO] Risolte {matchingCandidates.Count} truppe base per Cultura={culture.StringId}, Albero={treeType}, Formazione={formationType} (Max Tier={highestMatchingTier})");
            foreach (var t in matchingCandidates)
            {
                Debug.Print($"[BKO]   -> Candidato: {t.StringId} ({t.Name}, Tier {t.Tier})");
            }

            _cache[cacheKey] = matchingCandidates;
            return matchingCandidates;
        }

        private static bool MatchesFormation(CharacterObject character, TroopFormationType formationType)
        {
            var formationClass = character.GetFormationClass();
            bool isMounted = character.IsMounted;
            bool isRanged = character.IsRanged;

            return formationType switch
            {
                TroopFormationType.Infantry => formationClass == FormationClass.Infantry || (!isMounted && !isRanged),
                TroopFormationType.Ranged => formationClass == FormationClass.Ranged || (!isMounted && isRanged),
                TroopFormationType.Cavalry => formationClass == FormationClass.Cavalry || (isMounted && !isRanged),
                TroopFormationType.HorseArcher => formationClass == FormationClass.HorseArcher || (isMounted && isRanged),
                _ => false
            };
        }

        public CultureObject? GetCulture(string cultureId)
        {
            if (string.IsNullOrEmpty(cultureId)) return null;

            // Rimuove eventuale prefisso "Culture." se presente (es. "Culture.vlandia" -> "vlandia")
            string cleanId = cultureId.StartsWith("Culture.", StringComparison.OrdinalIgnoreCase)
                ? cultureId.Substring(8)
                : cultureId;

            return MBObjectManager.Instance?.GetObject<CultureObject>(cleanId);
        }
    }
}
