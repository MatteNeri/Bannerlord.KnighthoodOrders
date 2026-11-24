using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ModuleManager;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public class KnighthoodOrderManager
    {
        private static KnighthoodOrderManager? _instance;
        public static KnighthoodOrderManager Instance => _instance ??= new KnighthoodOrderManager();

        private readonly Dictionary<string, KnighthoodOrder> _orders = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, KnighthoodOrder> _orderByTroopId = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, OrderProgressionDefinition> _progression = new();
        private readonly Dictionary<string, string> _relicHelmetAttributeByItemId = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<KnighthoodOrder> Orders => _orders.Values;
        public IReadOnlyDictionary<int, OrderProgressionDefinition> Progression => _progression;
        public IReadOnlyDictionary<string, string> RelicHelmetAttributeByItemId => _relicHelmetAttributeByItemId;

        public void Clear()
        {
            _orders.Clear();
            _orderByTroopId.Clear();
            _progression.Clear();
            _relicHelmetAttributeByItemId.Clear();
            OutlawQuestConfiguration.Instance.Clear();
            OrderBannerService.ResetSessionCache();
        }

        public KnighthoodOrder? GetOrderById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _orders.TryGetValue(id, out var order) ? order : null;
        }

        public KnighthoodOrder? GetOrderByTroopId(string? troopId)
        {
            if (string.IsNullOrEmpty(troopId)) return null;
            return _orderByTroopId.TryGetValue(troopId!, out var order) ? order : null;
        }

        public List<KnighthoodOrder> GetOrdersByCulture(string cultureId)
        {
            var list = new List<KnighthoodOrder>();
            foreach (var order in _orders.Values)
            {
                if (string.Equals(order.CultureId, cultureId, StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(order);
                }
            }
            return list;
        }

        /// <summary>
        /// Esegue l'auto-discovery di knighthood_orders.xml in tutti i moduli attivi.
        /// </summary>
        public void LoadAllOrders()
        {
            _orders.Clear();
            _orderByTroopId.Clear();
            _relicHelmetAttributeByItemId.Clear();
            OutlawQuestConfiguration.Instance.Clear();
            Debug.Print("[BKO] KnighthoodOrderManager: Inizio scansione ordini tra i moduli attivi...");

            var activeModules = ModuleHelper.GetActiveModules();
            if (activeModules == null)
            {
                Debug.Print("[BKO] Nessun modulo attivo trovato.");
                return;
            }

            foreach (var module in activeModules)
            {
                try
                {
                    string xmlPath = Path.Combine(module.FolderPath, "ModuleData", "knighthood_orders.xml");
                    if (File.Exists(xmlPath))
                    {
                        Debug.Print($"[BKO] Trovato file ordini nel modulo '{module.Id}': {xmlPath}");
                        LoadOrdersFromXmlFile(xmlPath, module.Id);
                    }
                }
                catch (Exception ex)
                {
                    Debug.Print($"[BKO] Errore durante la scansione del modulo '{module.Id}': {ex.Message}");
                }
            }

            ValidateRivalReferences();

            Debug.Print($"[BKO] Caricamento completato. Totale ordini caricati: {_orders.Count}");
            int count = KnighthoodOrderManager.Instance.Orders.Count;
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Active! Loaded {count} order(s).",
                Color.FromUint(0xFF33CC33)));
        }

        public void LoadOrdersFromXmlFile(string xmlPath, string moduleId)
        {
            try
            {
                var doc = new XmlDocument();
                doc.Load(xmlPath);

                var root = doc.DocumentElement;
                if (root == null || root.Name != "KnighthoodOrders")
                {
                    Debug.Print($"[BKO] Il file {xmlPath} non ha il tag radice <KnighthoodOrders> corretto.");
                    return;
                }

                foreach (XmlNode node in root.ChildNodes)
                {
                    if (node.NodeType != XmlNodeType.Element) continue;
                    if (node.Name == "Progression")
                    {
                        ParseProgression((XmlElement)node, moduleId);
                    }
                    else if (node.Name == "OutlawQuest")
                    {
                        try
                        {
                            OutlawQuestConfiguration.Instance.Load((XmlElement)node,
                                string.Equals(moduleId, "Bannerlord.KnighthoodOrders", StringComparison.OrdinalIgnoreCase));
                        }
                        catch (Exception ex) { Debug.Print($"[BKO] Invalid OutlawQuest configuration in '{moduleId}': {ex.Message}"); }
                    }
                    else if (node.Name == "KnighthoodOrder")
                    {
                        var order = ParseOrderElement((XmlElement)node, moduleId);
                        if (order != null && !string.IsNullOrEmpty(order.Id))
                        {
                            _orders[order.Id] = order;
                            IndexOrderTroops(order);
                            Debug.Print($"[BKO] Registrato ordine '{order.Id}' ({order.Name}) [Cultura: {order.CultureId}, Truppe: {order.Troops.Count}]");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Errore nel parsing di {xmlPath}: {ex.Message}");
            }
        }

        private void IndexOrderTroops(KnighthoodOrder order)
        {
            // Remove stale mappings if a sub-mod overrides an existing order ID.
            var staleKeys = _orderByTroopId
                .Where(pair => string.Equals(pair.Value.Id, order.Id, StringComparison.OrdinalIgnoreCase))
                .Select(pair => pair.Key)
                .ToList();
            foreach (string key in staleKeys)
                _orderByTroopId.Remove(key);

            foreach (var troop in order.Troops)
            {
                if (!string.IsNullOrWhiteSpace(troop.Id))
                    _orderByTroopId[troop.Id] = order;
            }
            if (!string.IsNullOrWhiteSpace(order.PreceptorId))
                _orderByTroopId[order.PreceptorId] = order;
        }

        private void ParseProgression(XmlElement element, string moduleId)
        {
            // Only the base module owns the shared table; contributed order files must not
            // replace a global progression definition as a side effect of load order.
            if (!string.Equals(moduleId, "Bannerlord.KnighthoodOrders", StringComparison.OrdinalIgnoreCase))
            {
                Debug.Print($"[BKO] Ignorata Progression globale nel modulo '{moduleId}': è riservata al modulo Bannerlord.KnighthoodOrders.");
                return;
            }

            var parsed = new Dictionary<int, OrderProgressionDefinition>();
            foreach (XmlNode node in element.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element || node.Name != "Rank") continue;
                var rankElement = (XmlElement)node;
                int rank = ParseInt(rankElement.GetAttribute("level"), -1);
                int points = ParseInt(rankElement.GetAttribute("points"), -1);
                if (rank < 1 || rank > 5 || points < 0 || parsed.ContainsKey(rank))
                {
                    Debug.Print($"[BKO] Progression non valida nel modulo '{moduleId}': livello/valori duplicati o fuori scala.");
                    return;
                }
                parsed.Add(rank, new OrderProgressionDefinition
                {
                    Rank = rank,
                    RankPointsRequired = points
                });
            }

            if (parsed.Count != 5 || Enumerable.Range(1, 5).Any(rank => !parsed.ContainsKey(rank)) ||
                parsed[1].RankPointsRequired != 0 ||
                Enumerable.Range(2, 4).Any(rank => parsed[rank].RankPointsRequired <= parsed[rank - 1].RankPointsRequired))
            {
                Debug.Print($"[BKO] Progression non valida nel modulo '{moduleId}': sono richiesti 5 livelli, punti crescenti dal livello 1 a 0.");
                return;
            }

            _progression.Clear();
            foreach (var pair in parsed) _progression.Add(pair.Key, pair.Value);
        }

        private KnighthoodOrder? ParseOrderElement(XmlElement element, string moduleId)
        {
            string id = element.GetAttribute("id");
            if (string.IsNullOrEmpty(id))
            {
                Debug.Print($"[BKO] Ordine senza attributo 'id' saltato nel modulo '{moduleId}'.");
                return null;
            }

            string reqModule = element.GetAttribute("required_module");
            if (!string.IsNullOrEmpty(reqModule))
            {
                var activeModules = ModuleHelper.GetActiveModules();
                bool moduleFound = false;
                if (activeModules != null)
                {
                    foreach (var m in activeModules)
                    {
                        if (string.Equals(m.Id, reqModule, StringComparison.OrdinalIgnoreCase))
                        {
                            moduleFound = true;
                            break;
                        }
                    }
                }
                if (!moduleFound)
                {
                    Debug.Print($"[BKO] Ordine '{id}' ignorato: il modulo/DLC richiesto '{reqModule}' non e' attivo.");
                    return null;
                }
            }

            var order = new KnighthoodOrder
            {
                Id = id,
                CultureId = element.GetAttribute("culture"),
                Name = new TextObject(element.GetAttribute("name")),
                Description = new TextObject(element.GetAttribute("description")),
                CanFoundChapter = ParseBool(element.GetAttribute("can_found_chapter"), true),
                IsLandless = ParseBool(element.GetAttribute("is_landless"), false),
                PreceptorId = element.GetAttribute("preceptor_id"),
                GrandmasterName = element.GetAttribute("grandmaster_name"),
                GrandmasterSettlementId = element.GetAttribute("grandmaster_settlement_id").Trim()
            };

            bool bannerElementSeen = false;
            foreach (XmlNode child in element.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element) continue;
                var el = (XmlElement)child;

                switch (el.Name)
                {
                    case "Banner":
                        if (!bannerElementSeen)
                        {
                            bannerElementSeen = true;
                            order.BannerCode = el.GetAttribute("code").Trim();
                            if (string.IsNullOrWhiteSpace(order.BannerCode))
                                Debug.Print($"[BKO] Ordine '{order.Id}': elemento <Banner> senza codice; verrà usato il comportamento visivo precedente.");
                            else if (!OrderBannerService.ValidateCodeStructure(order.BannerCode, out string bannerReason))
                                Debug.Print($"[BKO] Ordine '{order.Id}': codice banner non valido ({bannerReason}); l'ordine resta caricato.");
                        }
                        else
                        {
                            Debug.Print($"[BKO] Ordine '{order.Id}': più elementi <Banner> rilevati; viene mantenuto il primo.");
                        }
                        break;

                    case "FoundingRequirements":
                        ParseFoundingRequirements(el, order.Requirements);
                        break;

                    case "MembershipRequirements":
                        ParseMembershipRequirements(el, order.MembershipRequirements);
                        break;

                    case "ChapterTiers":
                        ParseChapterTiers(el, order.ChapterTiers);
                        break;

                    case "SettlementEffects":
                        ParseSettlementEffects(el, order.Effects);
                        break;

                    case "PatrolSettings":
                        ParsePatrolSettings(el, order.Patrol);
                        break;

                    case "RivalOrders":
                        ParseRivalOrders(el, order.Id, order.RivalOrderIds);
                        break;

                    case "Troops":
                        ParseTroops(el, order.Troops);
                        break;

                    case "InvestitureRewards":
                        ParseInvestitureRewards(el, order.InvestitureRewards, moduleId, order.Id);
                        break;

                    case "Armory":
                        ParseArmory(el, order.ArmoryItems, moduleId, order.Id);
                        break;
                }
            }

            return order;
        }

        private void ParseFoundingRequirements(XmlElement el, FoundingRequirements req)
        {
            req.MinClanTier = ParseInt(el.GetAttribute("min_clan_tier"), req.MinClanTier);
            req.MinSettlementSecurity = ParseFloat(el.GetAttribute("min_settlement_security"), req.MinSettlementSecurity);
            req.GoldCost = ParseInt(el.GetAttribute("gold_cost"), req.GoldCost);
            req.InfluenceCost = ParseInt(el.GetAttribute("influence_cost"), req.InfluenceCost);
            req.MinRelation = ParseInt(el.GetAttribute("min_relation"), req.MinRelation);

            string allowedTypes = el.GetAttribute("allow_settlement_types");
            if (!string.IsNullOrEmpty(allowedTypes))
            {
                req.AllowedSettlementTypes = allowedTypes.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            }
        }

        private static void ParseMembershipRequirements(XmlElement el, MembershipRequirements req)
        {
            req.MinClanTier = ParseInt(el.GetAttribute("min_clan_tier"), req.MinClanTier);
            req.MinRelation = ParseInt(el.GetAttribute("min_relation"), req.MinRelation);
            req.MinClanTier = Math.Max(0, Math.Min(6, req.MinClanTier));
            req.MinRelation = Math.Max(-100, Math.Min(100, req.MinRelation));
        }

        private void ParseChapterTiers(XmlElement el, Dictionary<int, ChapterTierRequirement> tiers)
        {
            foreach (XmlNode node in el.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Element && node.Name == "Tier")
                {
                    var tierEl = (XmlElement)node;
                    int level = ParseInt(tierEl.GetAttribute("level"), 1);
                    int gold = ParseInt(tierEl.GetAttribute("gold_cost"), 25000);
                    int influence = ParseInt(tierEl.GetAttribute("influence_cost"), 80);
                    int days = ParseInt(tierEl.GetAttribute("upgrade_days"), 5);

                    tiers[level] = new ChapterTierRequirement(level, gold, influence, days);
                }
            }
        }

        private void ParseSettlementEffects(XmlElement el, SettlementEffects effects)
        {
            effects.SecurityBonus = ParseFloat(el.GetAttribute("security_bonus"), effects.SecurityBonus);
            effects.LoyaltyBonus = ParseFloat(el.GetAttribute("loyalty_bonus"), effects.LoyaltyBonus);
            effects.GarrisonXpBonus = ParseInt(el.GetAttribute("garrison_xp_bonus"), effects.GarrisonXpBonus);
            effects.FoodDrain = ParseFloat(el.GetAttribute("food_drain"), effects.FoodDrain);
            effects.TaxPenaltyPercentage = ParseFloat(el.GetAttribute("tax_penalty_percentage"), effects.TaxPenaltyPercentage);
            effects.ProsperityBonus = ParseFloat(el.GetAttribute("prosperity_bonus"), effects.ProsperityBonus);
        }

        private void ParsePatrolSettings(XmlElement el, PatrolSettings patrol)
        {
            patrol.Enabled = ParseBool(el.GetAttribute("enabled"), patrol.Enabled);
            patrol.PartyTemplate = el.GetAttribute("party_template");
            patrol.SpawnIntervalDays = ParseInt(el.GetAttribute("spawn_interval_days"), patrol.SpawnIntervalDays);
            patrol.MaxSimultaneousPatrols = ParseInt(el.GetAttribute("max_simultaneous_patrols"), patrol.MaxSimultaneousPatrols);
        }

        private void ParseRivalOrders(XmlElement el, string orderId, List<string> rivals)
        {
            foreach (XmlNode node in el.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Element && node.Name == "Rival")
                {
                    var rivalElement = (XmlElement)node;
                    string rivalId = rivalElement.GetAttribute("id").Trim();
                    string legacyId = rivalElement.GetAttribute("order_id").Trim();
                    if (string.IsNullOrEmpty(rivalId))
                    {
                        rivalId = legacyId;
                    }
                    else if (!string.IsNullOrEmpty(legacyId) && !string.Equals(rivalId, legacyId, StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.Print($"[BKO] Warning: ordine '{orderId}', Rival con id='{rivalId}' e order_id='{legacyId}' discordanti; prevale 'id'.");
                    }

                    // penalty non ha una semantica definita: non attribuirgli effetti di gameplay.
                    if (string.IsNullOrEmpty(rivalId))
                    {
                        Debug.Print($"[BKO] Warning: ordine '{orderId}', Rival senza 'id' o 'order_id' valido ignorato.");
                    }
                    else if (!rivals.Exists(id => string.Equals(id, rivalId, StringComparison.OrdinalIgnoreCase)))
                    {
                        rivals.Add(rivalId);
                    }
                }
            }
        }

        private void ValidateRivalReferences()
        {
            // Solo dopo l'auto-discovery: il bersaglio può essere definito in un modulo successivo.
            foreach (var order in _orders.Values)
            {
                foreach (string rivalId in order.RivalOrderIds)
                {
                    if (!_orders.ContainsKey(rivalId))
                    {
                        Debug.Print($"[BKO] Warning: ordine '{order.Id}', riferimento Rival '{rivalId}' non presente tra gli ordini caricati (modulo assente o definizione inesistente).");
                    }
                }
            }
        }

        private void ParseTroops(XmlElement el, List<OrderTroopDefinition> troops)
        {
            foreach (XmlNode node in el.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Element && node.Name == "Troop")
                {
                    var troopEl = (XmlElement)node;
                    string id = troopEl.GetAttribute("id");
                    if (string.IsNullOrEmpty(id)) continue;

                    var troop = new OrderTroopDefinition
                    {
                        Id = id,
                        Role = troopEl.GetAttribute("role"),
                        Tier = ParseInt(troopEl.GetAttribute("tier"), 7),
                        MinChapterTier = ParseInt(troopEl.GetAttribute("min_chapter_tier"), 1),
                        Name = new TextObject(troopEl.GetAttribute("name")),
                        ConversionGoldCost = ParseInt(troopEl.GetAttribute("conversion_gold_cost"), 500),
                        ConversionInfluenceCost = ParseInt(troopEl.GetAttribute("conversion_influence_cost"), 3),
                        TrainingDays = ParseInt(troopEl.GetAttribute("training_days"), 3),
                        FallbackBaseTroopId = troopEl.GetAttribute("fallback_base_troop")
                    };

                    bool knight = troops.Count == 1;
                    troop.RecruitPackageSize = ParseInt(troopEl.GetAttribute("recruit_package_size"), knight ? 1 : 2);
                    troop.RecruitMinRank = ParseInt(troopEl.GetAttribute("recruit_min_rank"), knight ? 3 : 2);
                    troop.RecruitMinChapterTier = ParseInt(troopEl.GetAttribute("recruit_min_chapter_tier"), knight ? 2 : 1);
                    troop.RecruitGoldCost = ParseInt(troopEl.GetAttribute("recruit_gold_cost"), knight ? 1500 : 1000);
                    troop.RecruitGoldCostRank4 = ParseInt(troopEl.GetAttribute("recruit_gold_cost_rank4"), knight ? 1275 : 850);

                    // Parsing TroopTreeType (Regular / Noble)
                    string baseTreeStr = troopEl.GetAttribute("base_tree");
                    if (Enum.TryParse<TroopTreeType>(baseTreeStr, true, out var baseTree))
                    {
                        troop.BaseTree = baseTree;
                    }

                    // Parsing TroopFormationType (Infantry / Ranged / Cavalry / HorseArcher)
                    string baseFormationStr = troopEl.GetAttribute("base_formation");
                    if (Enum.TryParse<TroopFormationType>(baseFormationStr, true, out var baseFormation))
                    {
                        troop.BaseFormation = baseFormation;
                    }

                    // Parsing CultureSourceType
                    string cultureSourceStr = troopEl.GetAttribute("culture_source");
                    if (Enum.TryParse<CultureSourceType>(cultureSourceStr, true, out var cultureSource))
                    {
                        troop.CultureSource = cultureSource;
                    }

                    troops.Add(troop);
                }
            }
        }

        private void ParseInvestitureRewards(XmlElement el, Dictionary<int, OrderInvestitureReward> rewards, string moduleId, string orderId)
        {
            foreach (XmlNode node in el.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Element && node.Name == "Reward")
                {
                    var rewardEl = (XmlElement)node;
                    int rank = ParseInt(rewardEl.GetAttribute("rank"), -1);
                    string itemId = rewardEl.GetAttribute("item");
                    string secondaryItemId = rewardEl.HasAttribute("secondary_item") ? rewardEl.GetAttribute("secondary_item") : string.Empty;
                    string qualityStr = rewardEl.HasAttribute("quality") ? rewardEl.GetAttribute("quality") : string.Empty;
                    string attributeId = rewardEl.HasAttribute("attribute") ? rewardEl.GetAttribute("attribute") : string.Empty;

                    if (rank < 3 || rank > 5 || string.IsNullOrEmpty(itemId))
                    {
                        Debug.Print($"[BKO] Ricompensa d'investitura non valida nel modulo '{moduleId}', ordine '{orderId}'.");
                        continue;
                    }

                    ItemQuality quality = ItemQuality.Common;
                    if (!string.IsNullOrEmpty(qualityStr) && Enum.TryParse<ItemQuality>(qualityStr, true, out var parsedQuality))
                    {
                        quality = parsedQuality;
                    }

                    var reward = new OrderInvestitureReward
                    {
                        Rank = rank,
                        ItemId = itemId,
                        SecondaryItemId = secondaryItemId,
                        Quality = quality,
                        AttributeId = attributeId
                    };

                    rewards[rank] = reward;

                    if (rank == 5 && !string.IsNullOrEmpty(attributeId))
                    {
                        _relicHelmetAttributeByItemId[itemId] = attributeId;
                    }
                }
            }
        }

        private void ParseArmory(XmlElement el, List<OrderArmoryItem> armoryItems, string moduleId, string orderId)
        {
            foreach (XmlNode node in el.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Element && node.Name == "Item")
                {
                    var itemEl = (XmlElement)node;
                    string id = itemEl.GetAttribute("id");
                    if (string.IsNullOrEmpty(id)) continue;

                    string rankStr = itemEl.GetAttribute("min_rank");
                    int rank = ParseArmoryRank(rankStr, moduleId, orderId, id);
                    int gold = ParseInt(itemEl.GetAttribute("gold_cost"), -1);
                    string category = itemEl.GetAttribute("category");

                    if (rank < 1 || rank > 5 || gold < 0)
                    {
                        Debug.Print($"[BKO] Offerta armeria non valida nel modulo '{moduleId}', ordine '{orderId}', oggetto '{id}'.");
                        continue;
                    }

                    if (armoryItems.Exists(existing => string.Equals(existing.ItemId, id, StringComparison.Ordinal)))
                    {
                        Debug.Print($"[BKO] Offerta armeria duplicata nel modulo '{moduleId}', ordine '{orderId}', oggetto '{id}'; viene mantenuta la prima.");
                        continue;
                    }

                    armoryItems.Add(new OrderArmoryItem(id, rank, gold, category));
                }
            }
        }

        private static int ParseArmoryRank(string rank, string moduleId, string orderId, string itemId)
        {
            if (int.TryParse(rank, out int numericRank))
            {
                if (numericRank >= 1 && numericRank <= 5) return numericRank;
                if (numericRank > 5 && numericRank <= 10)
                {
                    int scaled = (numericRank + 1) / 2;
                    return Math.Max(1, Math.Min(5, scaled));
                }
            }

            // Compatibility aliases for third-party order files authored against the previous enum.
            int legacyRank = rank.ToLowerInvariant() switch
            {
                "laybrother" => 2,
                "knightbrother" => 3,
                "commander" => 4,
                "grandmaster" => 5,
                _ => -1
            };
            if (legacyRank > 0)
            {
                Debug.Print($"[BKO] min_rank='{rank}' deprecato nel modulo '{moduleId}', ordine '{orderId}', oggetto '{itemId}'; usare '{legacyRank}'.");
                return legacyRank;
            }

            Debug.Print($"[BKO] min_rank='{rank}' non valido nel modulo '{moduleId}', ordine '{orderId}', oggetto '{itemId}'. È richiesto un numero da 1 a 5.");
            return -1;
        }

        private static int ParseInt(string value, int fallback)
        {
            return int.TryParse(value, out int result) ? result : fallback;
        }

        private static float ParseFloat(string value, float fallback)
        {
            return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float result) ? result : fallback;
        }

        private static bool ParseBool(string value, bool fallback)
        {
            return bool.TryParse(value, out bool result) ? result : fallback;
        }
    }
}
