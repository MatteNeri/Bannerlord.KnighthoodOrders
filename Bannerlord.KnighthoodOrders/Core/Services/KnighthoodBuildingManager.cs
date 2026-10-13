using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public class KnighthoodBuildingManager
    {
        private static KnighthoodBuildingManager? _instance;
        public static KnighthoodBuildingManager Instance => _instance ??= new KnighthoodBuildingManager();

        public const string BuildingIdPrefix = "bko_chapter_";

        public static bool CanOrderHaveChapter(KnighthoodOrder? order)
        {
            return order != null && !order.IsLandless && order.CanFoundChapter;
        }

        public static bool CanOrderHaveChapterInSettlement(KnighthoodOrder? order, Settlement? settlement)
        {
            if (!CanOrderHaveChapter(order) || settlement?.Town == null || (!settlement.IsTown && !settlement.IsCastle))
            {
                return false;
            }

            return order!.Requirements.IsSettlementTypeAllowed(settlement.IsTown ? "Town" : "Castle");
        }

        public string GetBuildingIdForOrder(string orderId)
        {
            return $"{BuildingIdPrefix}{orderId}";
        }

        public string? GetOrderIdFromBuildingId(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId) || !buildingId.StartsWith(BuildingIdPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            return buildingId.Substring(BuildingIdPrefix.Length);
        }

        public BuildingType? GetBuildingTypeForOrder(string orderId)
        {
            string buildingId = GetBuildingIdForOrder(orderId);
            return MBObjectManager.Instance?.GetObject<BuildingType>(buildingId);
        }

        public KnighthoodOrder? GetOrderForBuilding(Building? building)
        {
            if (building?.BuildingType == null) return null;
            string? orderId = GetOrderIdFromBuildingId(building.BuildingType.StringId);
            return !string.IsNullOrEmpty(orderId) ? KnighthoodOrderManager.Instance.GetOrderById(orderId!) : null;
        }

        public Building? GetChapterBuilding(Settlement? settlement)
        {
            if (settlement?.Town?.Buildings == null) return null;

            foreach (var b in settlement.Town.Buildings)
            {
                if (b?.BuildingType?.StringId != null &&
                    b.BuildingType.StringId.StartsWith(BuildingIdPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return b;
                }
            }
            return null;
        }

        public bool HasChapterBuilding(Settlement? settlement)
        {
            return GetChapterBuilding(settlement) != null;
        }

        public bool RemoveChapterBuildingFromSettlement(Settlement settlement)
        {
            if (settlement?.Town == null) return false;
            var bld = GetChapterBuilding(settlement);
            if (bld != null)
            {
                settlement.Town.Buildings.Remove(bld);
                if (settlement.Town.BuildingsInProgress != null && settlement.Town.BuildingsInProgress.Contains(bld))
                {
                    var newQueue = new Queue<Building>();
                    while (settlement.Town.BuildingsInProgress.Count > 0)
                    {
                        var item = settlement.Town.BuildingsInProgress.Dequeue();
                        if (item != bld) newQueue.Enqueue(item);
                    }
                    settlement.Town.BuildingsInProgress = newQueue;
                }
                Debug.Print($"[BKO] Rimosso edificio capitolo da '{settlement.Name}'.");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Registra dinamicamente un BuildingType per uno specifico Ordine solo su richiesta (quando un capitolo viene concesso o sincronizzato).
        /// In questo modo il gioco base NON popola automaticamente tutti i feudi a inizio partita.
        /// </summary>
        public BuildingType? RegisterBuildingTypeForOrder(KnighthoodOrder order)
        {
            if (Game.Current?.ObjectManager == null || !CanOrderHaveChapter(order)) return null;

            string buildingId = GetBuildingIdForOrder(order.Id);
            var existing = MBObjectManager.Instance.GetObject<BuildingType>(buildingId);
            if (existing != null) return existing;

            try
            {
                var buildingType = Game.Current.ObjectManager.RegisterPresumedObject(new BuildingType(buildingId));

                TextObject name = new TextObject("{=bko_bld_title}Chapterhouse of the " + order.Name);
                TextObject explanation = order.Description;
                // Costi di costruzione in punti produzione (allineati ai progetti militari rapidi: 600, 1200, 2000)
                int[] productionCosts = new int[] { 600, 1200, 2000 };

                var eff = order.Effects;
                var effectsList = new List<Tuple<BuildingEffectEnum, BuildingEffectIncrementType, float, float, float>>();

                if (eff.SecurityBonus > 0f)
                {
                    effectsList.Add(new Tuple<BuildingEffectEnum, BuildingEffectIncrementType, float, float, float>(
                        BuildingEffectEnum.SecurityPerDay,
                        BuildingEffectIncrementType.Add,
                        eff.SecurityBonus,
                        eff.SecurityBonus * 1.5f,
                        eff.SecurityBonus * 2.0f));
                }

                if (eff.LoyaltyBonus > 0f)
                {
                    effectsList.Add(new Tuple<BuildingEffectEnum, BuildingEffectIncrementType, float, float, float>(
                        BuildingEffectEnum.Loyalty,
                        BuildingEffectIncrementType.Add,
                        eff.LoyaltyBonus,
                        eff.LoyaltyBonus * 1.5f,
                        eff.LoyaltyBonus * 2.0f));
                }

                if (eff.ProsperityBonus > 0f)
                {
                    effectsList.Add(new Tuple<BuildingEffectEnum, BuildingEffectIncrementType, float, float, float>(
                        BuildingEffectEnum.Prosperity,
                        BuildingEffectIncrementType.Add,
                        eff.ProsperityBonus,
                        eff.ProsperityBonus * 1.5f,
                        eff.ProsperityBonus * 2.0f));
                }

                if (eff.FoodDrain > 0f)
                {
                    effectsList.Add(new Tuple<BuildingEffectEnum, BuildingEffectIncrementType, float, float, float>(
                        BuildingEffectEnum.FoodConsumption,
                        BuildingEffectIncrementType.Add,
                        eff.FoodDrain,
                        eff.FoodDrain * 1.5f,
                        eff.FoodDrain * 2.0f));
                }

                if (eff.GarrisonXpBonus > 0)
                {
                    effectsList.Add(new Tuple<BuildingEffectEnum, BuildingEffectIncrementType, float, float, float>(
                        BuildingEffectEnum.ExperiencePerDay,
                        BuildingEffectIncrementType.Add,
                        eff.GarrisonXpBonus,
                        eff.GarrisonXpBonus * 1.5f,
                        eff.GarrisonXpBonus * 2.0f));
                }

                if (eff.TaxPenaltyPercentage > 0f)
                {
                    effectsList.Add(new Tuple<BuildingEffectEnum, BuildingEffectIncrementType, float, float, float>(
                        BuildingEffectEnum.TaxPerDay,
                        BuildingEffectIncrementType.AddFactor,
                        -eff.TaxPenaltyPercentage,
                        -eff.TaxPenaltyPercentage * 1.25f,
                        -eff.TaxPenaltyPercentage * 1.5f));
                }

                buildingType.Initialize(
                    name,
                    explanation,
                    productionCosts,
                    effectsList.ToArray(),
                    isMilitaryProject: true,
                    varianceChance: 0f,
                    startLevel: 0
                );

                Debug.Print($"[BKO] Registrato con successo BuildingType '{buildingId}' per '{order.Name}'.");
                return buildingType;
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Errore nella registrazione del BuildingType per '{order.Id}': {ex.Message}");
                return null;
            }
        }

        public void RegisterBuildingTypes()
        {
            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                RegisterBuildingTypeForOrder(order);
            }
        }

        /// <summary>
        /// Aggiunge l'edificio del capitolo all'insediamento a un livello specificato (0 = cantiere, 1..3 = attivo).
        /// </summary>
        public Building? AddChapterBuildingToSettlement(Settlement settlement, KnighthoodOrder order, int initialLevel = 0)
        {
            if (!CanOrderHaveChapterInSettlement(order, settlement)) return null;

            var existing = GetChapterBuilding(settlement);
            if (existing != null)
            {
                return string.Equals(existing.BuildingType.StringId, GetBuildingIdForOrder(order.Id), StringComparison.OrdinalIgnoreCase)
                    ? existing
                    : null;
            }

            var buildingType = GetBuildingTypeForOrder(order.Id) ?? RegisterBuildingTypeForOrder(order);
            if (buildingType == null)
            {
                Debug.Print($"[BKO] Impossibile trovare o creare BuildingType per '{order.Id}'.");
                return null;
            }

            Building? building = null;
            try
            {
                var town = settlement.Town!;
                building = new Building(buildingType, town, 0f, initialLevel);
                settlement.Town.Buildings.Add(building);

                if (initialLevel == 0 && settlement.Town.BuildingsInProgress != null && !settlement.Town.BuildingsInProgress.Contains(building))
                {
                    settlement.Town.BuildingsInProgress.Enqueue(building);
                }

                Debug.Print($"[BKO] Aggiunto edificio '{buildingType.StringId}' a '{settlement.Name}' (Livello {initialLevel}).");
                if (initialLevel == 0)
                {
                    CampaignDiagnosticsLogger.Log("construction_initialized", new
                    {
                        settlement_id = settlement.StringId,
                        order_id = order.Id,
                        chapter_tier = initialLevel,
                        building_id = buildingType.StringId,
                        progress = building.BuildingProgress,
                        queued = town.BuildingsInProgress?.Contains(building) == true
                    });
                }
                return building;
            }
            catch (Exception ex)
            {
                if (building != null)
                {
                    settlement.Town?.Buildings.Remove(building);
                    if (settlement.Town != null) RemoveFromConstructionQueue(settlement.Town, building);
                }
                Debug.Print($"[BKO] Errore nell'aggiunta dell'edificio a '{settlement.Name}': {ex.Message}");
                return null;
            }
        }

        public bool PrioritizeChapterBuilding(Settlement settlement, Building building)
        {
            var queue = settlement?.Town?.BuildingsInProgress;
            if (queue == null || building == null || !queue.Contains(building)) return false;

            var prioritizedQueue = new Queue<Building>();
            prioritizedQueue.Enqueue(building);
            foreach (var queuedBuilding in queue)
            {
                if (queuedBuilding != building) prioritizedQueue.Enqueue(queuedBuilding);
            }

            settlement!.Town!.BuildingsInProgress = prioritizedQueue;
            return true;
        }

        private static void RemoveFromConstructionQueue(Town town, Building building)
        {
            var queue = town.BuildingsInProgress;
            if (queue == null || !queue.Contains(building)) return;

            var remaining = new Queue<Building>();
            foreach (var queuedBuilding in queue)
            {
                if (queuedBuilding != building) remaining.Enqueue(queuedBuilding);
            }
            town.BuildingsInProgress = remaining;
        }

        /// <summary>
        /// Sincronizza i capitoli esistenti nei salvataggi precedenti registrando il tipo e creando il relativo Building nativo.
        /// </summary>
        public void SyncExistingChapters(IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (chapters == null) return;

            foreach (var kvp in chapters)
            {
                var settlement = Settlement.Find(kvp.Key);
                if (settlement?.Town == null) continue;

                var order = KnighthoodOrderManager.Instance.GetOrderById(kvp.Value.OrderId);
                if (order == null) continue;

                RegisterBuildingTypeForOrder(order);

                var bld = GetChapterBuilding(settlement);
                if (bld == null)
                {
                    int level = Math.Max(0, kvp.Value.ChapterTier);
                    bld = AddChapterBuildingToSettlement(settlement, order, level);
                    Debug.Print($"[BKO] Retroattivamente sincronizzato edificio del capitolo per '{settlement.Name}' a Livello {level}.");
                }

                // Se il capitolo o l'edificio è ancora in cantiere (Livello 0), assicura che sia nella coda di costruzione attiva
                if (bld != null && bld.CurrentLevel == 0 && settlement.Town.BuildingsInProgress != null)
                {
                    if (!settlement.Town.BuildingsInProgress.Contains(bld))
                    {
                        settlement.Town.BuildingsInProgress.Enqueue(bld);
                        Debug.Print($"[BKO] Reinserito cantiere del capitolo '{order.Id}' nella coda di costruzione di '{settlement.Name}'.");
                    }
                }
            }
        }
    }
}
