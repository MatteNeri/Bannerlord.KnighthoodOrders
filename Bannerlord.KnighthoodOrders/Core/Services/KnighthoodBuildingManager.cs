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

        /// <summary>
        /// Registra dinamicamente un BuildingType per ogni Ordine valido (non landless e con can_found_chapter).
        /// </summary>
        public void RegisterBuildingTypes()
        {
            if (Game.Current?.ObjectManager == null) return;

            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (order.IsLandless || !order.CanFoundChapter) continue;

                string buildingId = GetBuildingIdForOrder(order.Id);
                var existing = MBObjectManager.Instance.GetObject<BuildingType>(buildingId);
                if (existing != null) continue;

                try
                {
                    var buildingType = Game.Current.ObjectManager.RegisterPresumedObject(new BuildingType(buildingId));

                    TextObject name = new TextObject("{=bko_bld_title}Chapterhouse of the " + order.Name);
                    TextObject explanation = order.Description;

                    // Costi di costruzione in punti produzione (martelli edili)
                    int[] productionCosts = new int[] { 1500, 2500, 4000 };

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
                }
                catch (Exception ex)
                {
                    Debug.Print($"[BKO] Errore nella registrazione del BuildingType per '{order.Id}': {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Aggiunge l'edificio del capitolo all'insediamento a un livello specificato (0 = cantiere, 1..3 = attivo).
        /// </summary>
        public Building? AddChapterBuildingToSettlement(Settlement settlement, KnighthoodOrder order, int initialLevel = 0)
        {
            if (settlement?.Town == null || order == null) return null;

            var existing = GetChapterBuilding(settlement);
            if (existing != null) return existing;

            var buildingType = GetBuildingTypeForOrder(order.Id);
            if (buildingType == null)
            {
                RegisterBuildingTypes();
                buildingType = GetBuildingTypeForOrder(order.Id);
            }

            if (buildingType == null)
            {
                Debug.Print($"[BKO] Impossibile trovare o creare BuildingType per '{order.Id}'.");
                return null;
            }

            try
            {
                var building = new Building(buildingType, settlement.Town, 100f, initialLevel);
                settlement.Town.Buildings.Add(building);
                Debug.Print($"[BKO] Aggiunto edificio '{buildingType.StringId}' a '{settlement.Name}' (Livello {initialLevel}).");
                return building;
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Errore nell'aggiunta dell'edificio a '{settlement.Name}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Sincronizza i capitoli esistenti nei salvataggi precedenti creando retroattivamente il relativo Building nativo.
        /// </summary>
        public void SyncExistingChapters(IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (chapters == null) return;

            foreach (var kvp in chapters)
            {
                var settlement = Settlement.Find(kvp.Key);
                if (settlement?.Town == null) continue;

                if (!HasChapterBuilding(settlement))
                {
                    var order = KnighthoodOrderManager.Instance.GetOrderById(kvp.Value.OrderId);
                    if (order != null)
                    {
                        int level = Math.Max(0, kvp.Value.ChapterTier);
                        AddChapterBuildingToSettlement(settlement, order, level);
                        Debug.Print($"[BKO] Retroattivamente sincronizzato edificio del capitolo per '{settlement.Name}' a Livello {level}.");
                    }
                }
            }
        }
    }
}
