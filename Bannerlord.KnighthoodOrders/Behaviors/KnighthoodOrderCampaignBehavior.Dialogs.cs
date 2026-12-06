using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;
using FaceGen = TaleWorlds.Core.FaceGen;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;
using SandBox;
using SandBox.Missions.MissionLogics;
using SandBox.Missions.MissionLogics.Arena;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Notifications;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Quests;
using Bannerlord.KnighthoodOrders.Settings;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Behaviors
{
    public partial class KnighthoodOrderCampaignBehavior
    {
        #region Preceptor Dialogue System

        private void AddDialogs(CampaignGameStarter starter)
        {
            // Dialogo Feudale del Conquistatore (Priorità 135 per decidere il destino del capitolo conquistato)
            starter.AddDialogLine(
                "bko_preceptor_feudal_decision_start",
                "start",
                "bko_preceptor_feudal_decision_player",
                "{=bko_preceptor_feudal_decision_text}My lord {PLAYER_NAME}, your banners now fly over {SETTLEMENT_NAME}. The Chapter of {ORDER_NAME} has guarded these walls by ancient charter. Do you confirm our charter, or do you ask us to leave?",
                conversation_preceptor_feudal_decision_on_condition,
                null,
                135
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_confirm",
                "bko_preceptor_feudal_decision_player",
                "bko_preceptor_feudal_confirm_resp",
                "{=bko_preceptor_feudal_confirm_text}I confirm your charter. The order will keep defending these walls under my protection.",
                null,
                conversation_preceptor_decision_confirm_on_consequence
            );

            starter.AddDialogLine(
                "bko_preceptor_feudal_confirm_resp",
                "bko_preceptor_feudal_confirm_resp",
                "bko_preceptor_options",
                "{=bko_preceptor_feudal_confirm_resp_text}You have our gratitude, my lord. The chapter stands with you, and our steel will defend your lands.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_expel",
                "bko_preceptor_feudal_decision_player",
                "close_window",
                "{=bko_preceptor_feudal_expel_text}I have no need of your order here. Hand over your treasury and leave this fief.",
                null,
                conversation_preceptor_decision_expel_on_consequence
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_delay",
                "bko_preceptor_feudal_decision_player",
                "close_window",
                "{=bko_preceptor_feudal_delay_text}I need time to decide. We will speak again.",
                null,
                null
            );

            // Dialogo di Consegna Diretta Incarico Completato dal Menu (Priorità 130)
            starter.AddDialogLine(
                "bko_preceptor_turnin_direct_start",
                "start",
                "bko_quest_ready_player_choice",
                "{=bko_quest_ready_greet}Word of your success in '{BKO_QUEST_TITLE}' has reached us before you, {PLAYER_TITLE}. How did it go?",
                () =>
                {
                    if (string.IsNullOrEmpty(_selectedQuestForTurnIn)) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return false;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var data = GetChapterData(settlement);
                    if (data == null) return false;

                    bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                        || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                        || character.StringId == "steel_lily_preceptor";
                    if (!isPreceptor) return false;

                    var quest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted);
                    if (quest == null) return false;

                    UpdatePreceptorDialogVariables(order);
                    MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                    return true;
                },
                null,
                130
            );

            // Dialogo di Investitura di Grado dell'Ordine (Priorità 125 per celebrare l'avanzamento di rango)
            starter.AddDialogLine(
                "bko_preceptor_investiture_start",
                "start",
                "bko_preceptor_investiture_player",
                "{=bko_preceptor_investiture_text}{INVESTITURE_SPEECH}",
                conversation_preceptor_investiture_on_condition,
                null,
                125
            );

            starter.AddPlayerLine(
                "bko_preceptor_investiture_accept",
                "bko_preceptor_investiture_player",
                "bko_preceptor_hub_return",
                "{=bko_player_investiture_accept}I accept the honor and offer my blade to {ORDER_NAME}.",
                null,
                conversation_preceptor_investiture_on_consequence
            );

            // Dialogo di Accesso Diretto alla Bacheca Incarichi dal Menu (Priorità 122)
            starter.AddDialogLine(
                "bko_preceptor_board_direct_start",
                "start",
                "bko_preceptor_board_choices",
                "{=bko_board_greeting_holder}{BKO_BOARD_GREETING}",
                () =>
                {
                    if (!_openQuestBoardOnConversation) return false;
                    _openQuestBoardOnConversation = false;

                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return false;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var data = GetChapterData(settlement);
                    if (data == null) return false;

                    bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                        || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                        || character.StringId == "steel_lily_preceptor";
                    if (!isPreceptor) return false;

                    UpdatePreceptorDialogVariables(order);

                    var offers = GetOrCreateChapterQuestBoard(order, settlement);
                    if (offers.Count == 0)
                    {
                        int daysRemaining = 7;
                        if (_boardRefreshTimeByOrder.TryGetValue(order.Id, out var refreshTime) && !refreshTime.IsPast)
                        {
                            daysRemaining = Math.Max(1, (int)refreshTime.RemainingDaysFromNow);
                        }
                        MBTextManager.SetTextVariable("DAYS", daysRemaining.ToString());
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", BkoText.T("{=bko_board_empty}The chapter has no tasks suited to your rank at the moment. Return in {DAYS} days.", ("DAYS", daysRemaining)));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", new TextObject("{=bko_board_greeting}These tasks await a champion of the chapter:"));
                    }

                    for (int i = 0; i < 3; i++)
                    {
                        var offer = GetBoardOffer(order.Id, i);
                        if (offer != null && !offer.IsExpired)
                        {
                            if (!IsMember(order.Id))
                            {
                                offer.RewardRankPoints = 0;
                                if (offer.QuestType == OrderQuestType.ArmoryDelivery ||
                                    offer.QuestType == OrderQuestType.WarhorseDelivery ||
                                    offer.QuestType == OrderQuestType.DeliverMessage ||
                                    offer.QuestType == OrderQuestType.VillageRelief ||
                                    offer.QuestType == OrderQuestType.PurgeOutlawHost)
                                {
                                    offer.RequiredRank = 0;
                                }
                            }
                            string rankTag = $"[{GetFormattedRequiredRank(offer.RequiredRank, IsMember(order.Id))}]";
                            string rewardSummary = IsMember(order.Id)
                                ? BkoText.S("{=bko_board_slot_reward_member}{GOLD} gold, +{POINTS} rank points", ("GOLD", offer.RewardGold.ToString("N0")), ("POINTS", offer.RewardRankPoints))
                                : BkoText.S("{=bko_board_slot_reward_outsider}{GOLD} gold, +{RELATION} relation", ("GOLD", offer.RewardGold.ToString("N0")), ("RELATION", offer.RewardRelation));
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", $"{offer.Title} {rankTag} ({rewardSummary})");
                        }
                        else
                        {
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", string.Empty);
                        }
                    }
                    return true;
                },
                null,
                122
            );

            // Rifiuto categorico del Precettore se il giocatore e bandito dall'Ordine
            starter.AddDialogLine(
                "bko_preceptor_banned",
                "start",
                "close_window",
                "{=bko_dialog_banned_preceptor}You have been branded an oathbreaker and cast out of our sacred Order. Leave before our guards put you to the sword!",
                () =>
                {
                    if (Settlement.CurrentSettlement == null) return false;
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsBannedFromOrder(order.Id)) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var data = GetChapterData(Settlement.CurrentSettlement);
                    return (data?.PreceptorHero != null && character == data.PreceptorHero.CharacterObject) ||
                           (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId) ||
                           character.StringId == "steel_lily_preceptor";
                },
                null,
                135
            );

            // Inizio conversazione con il Precettore (Saluto standard snello)
            starter.AddDialogLine(
                "bko_preceptor_start",
                "start",
                "bko_preceptor_options",
                "{=bko_preceptor_hello}Greetings, {PLAYER_TITLE}. How may the chapter of {ORDER_NAME} serve you?",
                conversation_preceptor_start_on_condition,
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_hub_return",
                "bko_preceptor_hub_return",
                "bko_preceptor_options",
                "{=bko_preceptor_hello}Greetings, {PLAYER_TITLE}. How may the chapter of {ORDER_NAME} serve you?",
                null,
                null
            );

            // Investitura Rango 1 -> 2: Prova di Disciplina
            starter.AddPlayerLine(
                "bko_preceptor_trial_1_2",
                "bko_preceptor_options",
                "bko_trial_1_2_check",
                "{=bko_trial_1_2_q}Preceptor, I have served with discipline and request investiture as a Lay Brother.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    return GetPlayerProgressionRank(order.Id) == 1 && GetOrderRankPoints(order.Id) >= 40;
                },
                null
            );

            starter.AddDialogLine(
                "bko_trial_1_2_success",
                "bko_trial_1_2_check",
                "bko_preceptor_options",
                "{=bko_trial_1_2_success_txt}You have shown rigor and devotion by fulfilling multiple duties for the Chapter. In the name of the Order, I welcome you as a Lay Brother.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetCompletedMemberDutyTypeCount(order.Id) >= 2;
                },
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order != null)
                    {
                        SetPlayerInvestedRank(order.Id, 2);
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_trial_1_2_need_duties",
                "bko_trial_1_2_check",
                "bko_preceptor_options",
                "{=bko_trial_1_2_need_duties_txt}Your honor grows, but the Trial of Discipline requires you to prove your versatility by completing at least 2 different types of chapter tasks (completed: {DUTY_COUNT}/2).",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    int count = order != null ? GetCompletedMemberDutyTypeCount(order.Id) : 0;
                    MBTextManager.SetTextVariable("DUTY_COUNT", count.ToString());
                    return count < 2;
                },
                null
            );

            // Investitura Rango 2 -> 3: Giudizio delle Armi
            starter.AddPlayerLine(
                "bko_preceptor_trial_2_3",
                "bko_preceptor_options",
                "bko_trial_2_3_desc",
                "{=bko_trial_2_3_q}I request the Trial of Arms to be admitted among the Knight Brothers.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    return GetPlayerProgressionRank(order.Id) == 2 && GetOrderRankPoints(order.Id) >= 120;
                },
                null
            );

            starter.AddDialogLine(
                "bko_trial_2_3_desc",
                "bko_trial_2_3_desc",
                "bko_trial_2_3_choices",
                "{=bko_trial_2_3_desc_txt}The way of the sword permits no hesitation. You will enter the arena on foot with your own gear and defeat three champions in sequence: one squire and two knights of the Order, without respite or healing. Are you ready?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_trial_2_3_accept",
                "bko_trial_2_3_choices",
                "bko_trial_2_3_accepted_reply",
                "{=bko_trial_2_3_accept_txt}I am ready. Let the Trial of Arms begin.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_trial_2_3_accepted_reply",
                "bko_trial_2_3_accepted_reply",
                "close_window",
                "{=bko_trial_2_3_accepted_reply_txt}Our champions await you in the arena lists. When you are ready, enter the Arena from the Chapterhouse to face the trial.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_trial_2_3_decline",
                "bko_trial_2_3_choices",
                "bko_preceptor_options",
                "{=bko_trial_2_3_decline_txt}Not yet, I need time to prepare.",
                null,
                null
            );

            // Investitura Rango 3 -> 4: Prova di Comando
            starter.AddPlayerLine(
                "bko_preceptor_trial_3_4",
                "bko_preceptor_options",
                "bko_trial_3_4_check",
                "{=bko_trial_3_4_q}I request the Trial of Command to take the rank of Knight Commander.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    bool alreadyOnTrial = GetActiveOrderQuests(order.Id).Any(q => q.QuestType == OrderQuestType.CommanderTrial);
                    return GetPlayerProgressionRank(order.Id) == 3 && GetOrderRankPoints(order.Id) >= 280 && !alreadyOnTrial;
                },
                null
            );

            starter.AddDialogLine(
                "bko_trial_3_4_busy",
                "bko_trial_3_4_check",
                "bko_preceptor_options",
                "{=bko_trial_active_quest_block}Before facing an Investiture Trial, you must complete your currently active Order task.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetActiveOrderQuest(order.Id) != null;
                },
                null,
                120
            );

            starter.AddDialogLine(
                "bko_trial_3_4_need_troops",
                "bko_trial_3_4_check",
                "bko_preceptor_options",
                "{=bko_trial_need_troops_txt}To undertake this trial you must lead at least {REQUIRED_TROOPS} brothers of {ORDER_NAME} in your party. You currently have {CURRENT_TROOPS}: you still need {MISSING_TROOPS} more.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null) return false;
                    int current = KnighthoodOrderQuest.CountOrderTroopsInMainParty(order);
                    int required = KnighthoodOrderQuest.CommanderTrialMinOrderTroops;
                    if (current >= required) return false;
                    MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                    MBTextManager.SetTextVariable("CURRENT_TROOPS", current);
                    MBTextManager.SetTextVariable("REQUIRED_TROOPS", required);
                    MBTextManager.SetTextVariable("MISSING_TROOPS", required - current);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_trial_3_4_desc",
                "bko_trial_3_4_check",
                "bko_trial_3_4_choices",
                "{=bko_trial_3_4_desc_txt}A Knight Commander must prove their worth in the open field. You have gathered a company worthy of the Order: confront and defeat the hostile veteran host threatening these lands. Do you accept the command?",
                null,
                null,
                100
            );

            starter.AddPlayerLine(
                "bko_trial_3_4_accept",
                "bko_trial_3_4_choices",
                "close_window",
                "{=bko_trial_3_4_accept_txt}I accept the command. I will lead our brothers to victory.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (settlement != null && order != null)
                    {
                        StartCommanderTrialQuest(settlement, order);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_trial_3_4_decline",
                "bko_trial_3_4_choices",
                "bko_preceptor_options",
                "{=bko_trial_3_4_decline_txt}I need to reorganize my forces first.",
                null,
                null
            );

            // Investitura Rango 4 -> 5: La Schiera Consacrata (accessibile anche dal Precettore)
            starter.AddPlayerLine(
                "bko_preceptor_trial_4_5",
                "bko_preceptor_options",
                "bko_preceptor_trial_4_5_check",
                "{=bko_preceptor_trial_4_5_q}I ask to lead the Consecrated Host to be proclaimed High Paladin.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    bool alreadyOnTrial = GetActiveOrderQuests(order.Id).Any(q => q.QuestType == OrderQuestType.HighPaladinTrial);
                    return GetPlayerProgressionRank(order.Id) == 4 && GetOrderRankPoints(order.Id) >= 520 && !alreadyOnTrial;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_trial_4_5_busy",
                "bko_preceptor_trial_4_5_check",
                "bko_preceptor_options",
                "{=bko_trial_active_quest_block}Before facing an Investiture Trial, you must complete your currently active Order task.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetActiveOrderQuest(order.Id) != null;
                },
                null,
                120
            );

            starter.AddDialogLine(
                "bko_preceptor_trial_4_5_need_troops",
                "bko_preceptor_trial_4_5_check",
                "bko_preceptor_options",
                "{=bko_trial_need_troops_txt}To undertake this trial you must lead at least {REQUIRED_TROOPS} brothers of {ORDER_NAME} in your party. You currently have {CURRENT_TROOPS}: you still need {MISSING_TROOPS} more.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null) return false;
                    int current = KnighthoodOrderQuest.CountOrderTroopsInMainParty(order);
                    int required = KnighthoodOrderQuest.HighPaladinTrialMinOrderTroops;
                    if (current >= required) return false;
                    MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                    MBTextManager.SetTextVariable("CURRENT_TROOPS", current);
                    MBTextManager.SetTextVariable("REQUIRED_TROOPS", required);
                    MBTextManager.SetTextVariable("MISSING_TROOPS", required - current);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_trial_4_5_desc",
                "bko_preceptor_trial_4_5_check",
                "bko_preceptor_trial_4_5_choices",
                "{=bko_trial_4_5_desc_txt}The mantle of High Paladin demands the supreme trial. Our rival's Grand Champion's Host marches near: you have assembled your Consecrated Host — face and defeat them in open battle. Only in victory shall our sacred relic crown your brow. Do you accept the trial?",
                null,
                null,
                100
            );

            starter.AddPlayerLine(
                "bko_preceptor_trial_4_5_accept",
                "bko_preceptor_trial_4_5_choices",
                "close_window",
                "{=bko_trial_4_5_accept_txt}For the honor of the Order, I will lead the Consecrated Host to victory.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (settlement != null && order != null)
                    {
                        StartHighPaladinTrialQuest(settlement, order);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_preceptor_trial_4_5_decline",
                "bko_preceptor_trial_4_5_choices",
                "bko_preceptor_options",
                "{=bko_trial_4_5_decline_txt}I must muster more brothers before daring such a feat.",
                null,
                null
            );

            // Uscita Volontaria e Bando Permanente (Precettore)
            starter.AddPlayerLine(
                "bko_preceptor_leave_order",
                "bko_preceptor_options",
                "bko_leave_order_warn",
                "{=bko_leave_order_q}I wish to renounce my vows and leave the Order.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && IsMember(order.Id);
                },
                null
            );

            starter.AddDialogLine(
                "bko_leave_order_warn",
                "bko_leave_order_warn",
                "bko_leave_order_choices",
                "{=bko_leave_order_warn_txt}Knightly vows are sacred. If you abandon the Order, you will be branded an oathbreaker and permanently exiled from all our chapters. You will lose 50 renown and our Grandmaster's regard will be ruined beyond repair. Do you confirm your decision?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_leave_order_confirm",
                "bko_leave_order_choices",
                "close_window",
                "{=bko_leave_order_confirm_txt}Yes, I renounce my vows and leave the Order forever.",
                null,
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order != null)
                    {
                        LeaveOrderWithPermanentBan(order);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_leave_order_cancel",
                "bko_leave_order_choices",
                "bko_preceptor_options",
                "{=bko_leave_order_cancel_txt}I spoke rashly. My vows stand firm.",
                null,
                null
            );

            starter.AddPlayerLine("bko_preceptor_join_order", "bko_preceptor_options", "bko_join_explanation",
                "{=bko_join_order}I wish to learn about joining this Order.",
                () =>
                {
                    var ord = GetChapterOrder(Settlement.CurrentSettlement);
                    return ord != null && !ord.IsCustomPlayerOrder && string.IsNullOrEmpty(_activePlayerOrderId);
                }, null);
            starter.AddDialogLine("bko_join_explanation", "bko_join_explanation", "bko_join_choice",
                "{=bko_join_explanation}You may swear yourself to only one order. You begin at Rank 1: chapter tasks and victories in battle grant rank points to advance through the 5 ranks, unlocking recruitment and the armory. Will you take the oath?", null, null);
            starter.AddPlayerLine("bko_join_oath", "bko_join_choice", "bko_join_response",
                "{=bko_join_oath}I swear to serve the Order and uphold its vows.", null,
                () => {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    string response = BkoText.S("{=bko_join_resp_unavailable}The Chapter is no longer available.");
                    if (order != null) {
                        if (TryJoinOrder(order, out string reason)) {
                            response = BkoText.S("{=bko_join_resp_welcome}Welcome to {ORDER_NAME}: you are now a Rank 1 member. Speak with me about tasks; recruitment and the armory follow your rank.", ("ORDER_NAME", order.Name));
                            UpdatePreceptorDialogVariables(order);
                        } else response = BkoText.S("{=bko_join_resp_rejected}The oath cannot be accepted: {REASON}", ("REASON", reason));
                    }
                    MBTextManager.SetTextVariable("BKO_JOIN_RESPONSE", response);
                });
            starter.AddDialogLine("bko_join_response", "bko_join_response", "bko_preceptor_options", "{=!}{BKO_JOIN_RESPONSE}", null, null);
            starter.AddPlayerLine("bko_join_cancel", "bko_join_choice", "bko_preceptor_hub_return", "{=bko_join_cancel}I need more time before taking the oath.", null, null);

            starter.AddPlayerLine(
                "bko_preceptor_relation_status",
                "bko_preceptor_options",
                "bko_preceptor_relation_status_response",
                "{=bko_relation_status}Why are some chapter services closed to me?",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetOrderRelation(order) < 0;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_relation_status_response",
                "bko_preceptor_relation_status_response",
                "bko_preceptor_options",
                "{=bko_relation_status_response}The order's trust has fallen below neutral: services stay suspended until your relation with our Grandmaster returns to at least 0. The chapter, garrison and patrols continue their duties regardless.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_turnin_confirm",
                "start",
                "bko_quest_ready_player_choice",
                "{=bko_quest_ready_greet}Word of your success in '{BKO_QUEST_TITLE}' has reached us before you, {PLAYER_TITLE}. How did it go?",
                () =>
                {
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;

                    var data = GetChapterData(settlement);
                    bool isPreceptor = (data?.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                        || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                        || character.StringId == "steel_lily_preceptor";
                    if (!isPreceptor) return false;

                    var quest = (!string.IsNullOrEmpty(_selectedQuestForTurnIn)
                        ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted)
                        : null) ?? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);
                    if (quest == null) return false;
                    _selectedQuestForTurnIn = quest.StringId;
                    UpdatePreceptorDialogVariables(order);
                    MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                    return true;
                },
                null,
                125
            );

            // Opzione Turn-in da bko_preceptor_options
            starter.AddPlayerLine(
                "bko_preceptor_options_turnin",
                "bko_preceptor_options",
                "bko_quest_ready_player_choice",
                "{=bko_preceptor_options_turnin_txt}I have fulfilled my duty: '{BKO_QUEST_TITLE}'.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var readyQuest = (!string.IsNullOrEmpty(_selectedQuestForTurnIn)
                        ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted)
                        : null) ?? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);
                    if (readyQuest == null) return false;
                    _selectedQuestForTurnIn = readyQuest.StringId;
                    MBTextManager.SetTextVariable("BKO_QUEST_TITLE", readyQuest.Title);
                    return true;
                },
                null
            );

            // Accesso all'hub gestione compiti del Capitolo
            starter.AddPlayerLine(
                "bko_preceptor_tasks_hub_entry",
                "bko_preceptor_options",
                "bko_preceptor_quest_evaluate",
                "{=bko_preceptor_tasks_hub_entry_txt}I wish to discuss tasks and duties for the Chapter.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var ord = settlement != null ? GetChapterOrder(settlement) : null;
                    return ord != null && !ord.IsCustomPlayerOrder;
                },
                null
            );

            // Opzione CKO: apri Sala d'Armi e Dottrina dal Precettore
            starter.AddPlayerLine(
                "bko_preceptor_cko_armory_open",
                "bko_preceptor_options",
                "close_window",
                "{=bko_preceptor_cko_armory_txt}Let us inspect the Order's armory and equipment.",
                () =>
                {
                    var ord = GetChapterOrder(Settlement.CurrentSettlement);
                    return ord != null && ord.IsCustomPlayerOrder;
                },
                () =>
                {
                    _openCustomOrderArmoryAfterConversation = true;
                }
            );

            // Opzione 1: Dottrina & Storia
            starter.AddPlayerLine(
                "bko_preceptor_ask_doctrine",
                "bko_preceptor_options",
                "bko_preceptor_doctrine_resp",
                "{=bko_dialog_lore}Tell me of the doctrine and duties of {ORDER_NAME}.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_doctrine_resp",
                "bko_preceptor_doctrine_resp",
                "bko_preceptor_options",
                "{=bko_dialog_lore_resp}\"{ORDER_DOCTRINE_DESC}\" This creed guides every knight and squire under our banner.",
                null,
                null
            );

            // Opzione 1B: Residenza del Gran Maestro
            starter.AddPlayerLine(
                "bko_preceptor_ask_grandmaster",
                "bko_preceptor_options",
                "bko_preceptor_grandmaster_resp",
                "{=bko_preceptor_gm_q}Where does {GRANDMASTER_NAME} reside?",
                conversation_preceptor_ask_grandmaster_on_condition,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_grandmaster_resp",
                "bko_preceptor_grandmaster_resp",
                "bko_preceptor_options",
                "{=bko_preceptor_gm_ans}{BKO_PRECEPTOR_GM_LOCATION_TEXT}",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_quest_claim_reward",
                "bko_quest_ready_player_choice",
                "bko_quest_reward_response",
                "{=bko_quest_claim_txt}The task is done, in the name of {ORDER_NAME}.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order != null)
                    {
                        var quest = (!string.IsNullOrEmpty(_selectedQuestForTurnIn)
                            ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted)
                            : null) ?? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);

                        if (quest != null && CompleteOrderQuestTurnIn(quest, out string summary))
                        {
                            MBTextManager.SetTextVariable("BKO_QUEST_REWARD_SUMMARY", summary);
                        }
                        else
                        {
                            MBTextManager.SetTextVariable("BKO_QUEST_REWARD_SUMMARY", BkoText.S("{=bko_quest_reward_fallback}The chapter acknowledges your service."));
                        }
                        _selectedQuestForTurnIn = null;
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_reward_response",
                "bko_quest_reward_response",
                "close_window",
                "{=bko_quest_reward_resp}The chapter thanks you, {PLAYER_TITLE}. Reward: {BKO_QUEST_REWARD_SUMMARY}",
                null,
                null
            );

            // Hub di Gestione Quest & Bacheca del Capitolo (Priorità 100)
            starter.AddDialogLine(
                "bko_preceptor_quest_hub",
                "bko_preceptor_quest_evaluate",
                "bko_preceptor_quest_hub_options",
                "{=bko_preceptor_quest_hub_text}The chapter needs champions, {PLAYER_TITLE}. You bear {ACTIVE_COUNT}/{MAX_ACTIVE} active tasks for {ORDER_NAME}. How will you serve?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var activeQuests = GetActiveOrderQuests(order.Id);
                    var rank = GetPlayerOrderRank(order.Id);
                    int maxActive = GetMaxActiveQuestsForRank(rank);

                    MBTextManager.SetTextVariable("ACTIVE_COUNT", activeQuests.Count.ToString());
                    MBTextManager.SetTextVariable("MAX_ACTIVE", maxActive.ToString());
                    MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
                    MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                    MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));

                    var armoryQuest = activeQuests.FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery && !q.IsObjectiveCompleted);
                    if (armoryQuest != null)
                    {
                        MBTextManager.SetTextVariable("ARMORY_CURRENT_COUNT", armoryQuest.GetCurrentArmoryItemCount().ToString());
                    }

                    var warhorseQuest = activeQuests.FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery);
                    if (warhorseQuest != null)
                    {
                        MBTextManager.SetTextVariable("WARHORSE_CURRENT_COUNT", warhorseQuest.GetCurrentWarhorseCount().ToString());
                        MBTextManager.SetTextVariable("WARHORSE_REQUIRED_COUNT", warhorseQuest.RequiredWarhorseCount.ToString());
                    }

                    return true;
                },
                null,
                100
            );

            // Opzione Hub: Consegna armi per quest Armeria
            starter.AddPlayerLine(
                "bko_hub_deliver_armory",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_armory_resp",
                "{=bko_hub_deliver_armory_txt}I have brought weapons and armor for the chapter armory ({ARMORY_CURRENT_COUNT}/6 Tier 3+ pieces ready).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var armoryQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery);
                    return armoryQuest != null;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_armory_success",
                "bko_preceptor_armory_resp",
                "bko_quest_ready_player_choice",
                "{=bko_armory_success}Fine work: they will strengthen our armory. The task is done — here is your reward.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var armoryQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery && q.IsObjectiveCompleted);
                    if (armoryQuest != null)
                    {
                        _selectedQuestForTurnIn = armoryQuest.StringId;
                        MBTextManager.SetTextVariable("BKO_QUEST_TITLE", armoryQuest.Title);
                        return true;
                    }
                    return false;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_armory_insufficient",
                "bko_preceptor_armory_resp",
                "bko_preceptor_quest_evaluate",
                "{=bko_armory_insufficient}You do not yet have 6 weapons or armor pieces of Tier 3+ in your baggage. Return when you do.",
                null,
                null,
                100
            );

            // Opzione Hub: Consegna cavalcature per quest Cavalli da Guerra
            starter.AddPlayerLine(
                "bko_hub_deliver_warhorses",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_warhorse_resp",
                "{=bko_hub_deliver_warhorses_txt}I have brought war mounts for the chapter stables ({WARHORSE_CURRENT_COUNT}/{WARHORSE_REQUIRED_COUNT} ready).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var warhorseQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery);
                    if (warhorseQuest == null) return false;
                    MBTextManager.SetTextVariable("WARHORSE_CURRENT_COUNT", warhorseQuest.GetCurrentWarhorseCount().ToString());
                    MBTextManager.SetTextVariable("WARHORSE_REQUIRED_COUNT", warhorseQuest.RequiredWarhorseCount.ToString());
                    return true;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_warhorse_success",
                "bko_preceptor_warhorse_resp",
                "bko_quest_ready_player_choice",
                "{=bko_warhorse_success}Fine animals: they will carry our knights into battle. The task is done — here is your reward.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var warhorseQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery && q.IsObjectiveCompleted);
                    if (warhorseQuest != null)
                    {
                        _selectedQuestForTurnIn = warhorseQuest.StringId;
                        MBTextManager.SetTextVariable("BKO_QUEST_TITLE", warhorseQuest.Title);
                        return true;
                    }
                    return false;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_warhorse_insufficient",
                "bko_preceptor_warhorse_resp",
                "bko_preceptor_quest_evaluate",
                "{=bko_warhorse_insufficient}You do not yet have {WARHORSE_REQUIRED_COUNT} war mounts in your baggage. Return when you have gathered them.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    var warhorseQuest = order != null
                        ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery)
                        : null;
                    int required = warhorseQuest?.RequiredWarhorseCount ?? KnighthoodOrderQuest.DefaultWarhorseRequiredCount;
                    MBTextManager.SetTextVariable("WARHORSE_REQUIRED_COUNT", required.ToString());
                    return true;
                },
                null,
                100
            );

            // Opzione Hub: Ispeziona la bacheca dell'ordine
            starter.AddPlayerLine(
                "bko_hub_board",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_board_menu",
                "{=bko_hub_board_txt}Let us examine the Chapter's quest board.",
                null,
                null
            );

            // Opzione Hub: Rivedi le quest attive
            starter.AddPlayerLine(
                "bko_hub_review_active",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_active_list",
                "{=bko_hub_review_active_txt}I wish to review my active tasks ({ACTIVE_COUNT}).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    return GetActiveOrderQuests(order.Id).Count > 0;
                },
                null
            );

            // Opzione Hub: Torna alle opzioni del precettore
            starter.AddPlayerLine(
                "bko_hub_back",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_hub_return",
                "{=bko_dialog_back}Let us discuss other matters.",
                null,
                null
            );

            // ==========================================
            // Bacheca delle Missioni del Capitolo (3 Slot)
            // ==========================================
            starter.AddDialogLine(
                "bko_preceptor_board_greeting",
                "bko_preceptor_board_menu",
                "bko_preceptor_board_choices",
                "{=bko_board_greeting_holder}{BKO_BOARD_GREETING}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var offers = GetOrCreateChapterQuestBoard(order, settlement);
                    if (offers.Count == 0)
                    {
                        int daysRemaining = 7;
                        if (_boardRefreshTimeByOrder.TryGetValue(order.Id, out var refreshTime) && !refreshTime.IsPast)
                        {
                            daysRemaining = Math.Max(1, (int)refreshTime.RemainingDaysFromNow);
                        }
                        MBTextManager.SetTextVariable("DAYS", daysRemaining.ToString());
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", BkoText.T("{=bko_board_empty}The chapter has no tasks suited to your rank at the moment. Return in {DAYS} days.", ("DAYS", daysRemaining)));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", new TextObject("{=bko_board_greeting}These tasks await a champion of the chapter:"));
                    }

                    for (int i = 0; i < 3; i++)
                    {
                        var offer = GetBoardOffer(order.Id, i);
                        if (offer != null && !offer.IsExpired)
                        {
                            string rankTag = $"[{GetFormattedRequiredRank(offer.RequiredRank, IsMember(order.Id))}]";
                            string rewardSummary = IsMember(order.Id)
                                ? BkoText.S("{=bko_board_slot_reward_member}{GOLD} gold, +{POINTS} rank points", ("GOLD", offer.RewardGold.ToString("N0")), ("POINTS", offer.RewardRankPoints))
                                : BkoText.S("{=bko_board_slot_reward_outsider}{GOLD} gold, +{RELATION} relation", ("GOLD", offer.RewardGold.ToString("N0")), ("RELATION", offer.RewardRelation));
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", $"{offer.Title} {rankTag} ({rewardSummary})");
                        }
                        else
                        {
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", string.Empty);
                        }
                    }

                    var activeQuests = GetActiveOrderQuests(order.Id);
                    MBTextManager.SetTextVariable("ACTIVE_COUNT", activeQuests.Count.ToString());
                    return true;
                },
                null
            );

            // Slot 0
            starter.AddPlayerLine(
                "bko_board_slot_0",
                "bko_preceptor_board_choices",
                "bko_preceptor_inspect_slot",
                "{BKO_SLOT_0_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, 0);
                    return offer != null && !offer.IsExpired;
                },
                () => { _selectedBoardSlot = 0; }
            );

            // Slot 1
            starter.AddPlayerLine(
                "bko_board_slot_1",
                "bko_preceptor_board_choices",
                "bko_preceptor_inspect_slot",
                "{BKO_SLOT_1_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, 1);
                    return offer != null && !offer.IsExpired;
                },
                () => { _selectedBoardSlot = 1; }
            );

            // Slot 2
            starter.AddPlayerLine(
                "bko_board_slot_2",
                "bko_preceptor_board_choices",
                "bko_preceptor_inspect_slot",
                "{BKO_SLOT_2_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, 2);
                    return offer != null && !offer.IsExpired;
                },
                () => { _selectedBoardSlot = 2; }
            );

            // Rivedi le quest attive
            starter.AddPlayerLine(
                "bko_board_review_active",
                "bko_preceptor_board_choices",
                "bko_preceptor_active_list",
                "{=bko_hub_review_active_txt}I wish to review my active tasks ({ACTIVE_COUNT}).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    return GetActiveOrderQuests(order.Id).Count > 0;
                },
                null
            );

            // Ritorno dalla Bacheca
            starter.AddPlayerLine(
                "bko_board_back",
                "bko_preceptor_board_choices",
                "close_window",
                "{=bko_board_back}Return to the Chapterhouse.",
                null,
                null
            );

            // Ispezione Dettagliata Slot Selezionato
            starter.AddDialogLine(
                "bko_preceptor_inspect_details",
                "bko_preceptor_inspect_slot",
                "bko_preceptor_inspect_choices",
                "{=bko_inspect_text}Task: {BKO_INSPECT_TITLE}\nRequired rank: {BKO_INSPECT_RANK}\nObjective: {BKO_INSPECT_DESC}\nReward: {BKO_INSPECT_REWARD_DESC} (14-day limit).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

                    if (!IsMember(order.Id))
                    {
                        offer.RewardRankPoints = 0;
                        if (offer.QuestType == OrderQuestType.ArmoryDelivery ||
                            offer.QuestType == OrderQuestType.WarhorseDelivery ||
                            offer.QuestType == OrderQuestType.DeliverMessage ||
                            offer.QuestType == OrderQuestType.VillageRelief ||
                            offer.QuestType == OrderQuestType.PurgeOutlawHost)
                        {
                            offer.RequiredRank = 0;
                        }
                    }

                    MBTextManager.SetTextVariable("BKO_INSPECT_TITLE", offer.Title);
                    MBTextManager.SetTextVariable("BKO_INSPECT_DESC", offer.Description);
                    MBTextManager.SetTextVariable("BKO_INSPECT_RANK", GetFormattedRequiredRank(offer.RequiredRank, IsMember(order.Id)));

                    if (IsMember(order.Id))
                    {
                        MBTextManager.SetTextVariable("BKO_INSPECT_REWARD_DESC", BkoText.S("{=bko_inspect_reward_member}{GOLD} gold, +{POINTS} rank points, +{RELATION} relation", ("GOLD", offer.RewardGold.ToString("N0")), ("POINTS", offer.RewardRankPoints), ("RELATION", offer.RewardRelation)));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_INSPECT_REWARD_DESC", BkoText.S("{=bko_inspect_reward_outsider}{GOLD} gold, +{RELATION} relation with {ORDER_NAME} (outsider reward)", ("GOLD", offer.RewardGold.ToString("N0")), ("ORDER_NAME", order.Name), ("RELATION", offer.RewardRelation)));
                    }
                    return true;
                },
                null
            );

            // Scelta 1: Accetta Quest (se sotto il limite di quest attive)
            starter.AddPlayerLine(
                "bko_inspect_accept",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_accepted_resp",
                "{=bko_inspect_accept_txt}I accept the task: it will be done.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

                    if (!IsMember(order.Id))
                    {
                        offer.RewardRankPoints = 0;
                        if (offer.QuestType == OrderQuestType.ArmoryDelivery ||
                            offer.QuestType == OrderQuestType.WarhorseDelivery ||
                            offer.QuestType == OrderQuestType.DeliverMessage ||
                            offer.QuestType == OrderQuestType.VillageRelief ||
                            offer.QuestType == OrderQuestType.PurgeOutlawHost)
                        {
                            offer.RequiredRank = 0;
                        }
                    }

                    var playerRank = GetPlayerOrderRank(order.Id);
                    if (playerRank < offer.RequiredRank) return false;

                    int maxActive = GetMaxActiveQuestsForRank(playerRank);
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    return activeQuests.Count < maxActive;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        _lastQuestAcceptSuccess = AcceptBoardQuest(order, settlement, _selectedBoardSlot, out _lastQuestAcceptFailureReason);
                        UpdatePreceptorDialogVariables(order);
                        if (!_lastQuestAcceptSuccess)
                        {
                            MBTextManager.SetTextVariable("BKO_ACCEPT_FAIL_REASON", _lastQuestAcceptFailureReason);
                            InformationManager.DisplayMessage(new InformationMessage(
                                BkoText.S("bko_msg_quest_accept_failed", "[Knighthood Orders] Cannot accept quest: {REASON}", ("REASON", _lastQuestAcceptFailureReason)),
                                Color.FromUint(0xFFFF6666)));
                        }
                    }
                    else
                    {
                        _lastQuestAcceptSuccess = false;
                        _lastQuestAcceptFailureReason = "No active chapter.";
                        MBTextManager.SetTextVariable("BKO_ACCEPT_FAIL_REASON", _lastQuestAcceptFailureReason);
                    }
                },
                100,
                (out TextObject explanation) => {
                    explanation = new TextObject("");
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    var offer = order == null ? null : GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer != null && order != null && IsQuestTypeOnCooldown(order.Id, offer.QuestType)) {
                        float cd = GetQuestTypeCooldownDaysRemaining(order.Id, offer.QuestType);
                        explanation = BkoText.T("bko_quest_on_cooldown_expl", "This type of task is on cooldown ({DAYS} days left).", ("DAYS", $"{cd:0.#}"));
                        return false;
                    }
                    if (settlement != null && offer?.QuestType == OrderQuestType.PurgeOutlawHost &&
                        !OutlawQuestConfiguration.Instance.TryResolve(settlement, out _, out _, out string reason)) {
                        explanation = new TextObject(reason);
                        return false;
                    }
                    return true;
                }
            );

            // Scelta 2: Limite Quest Raggiunto (Informativo)
            starter.AddPlayerLine(
                "bko_inspect_limit_reached",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_limit_resp",
                "{=bko_inspect_limit_txt}I already have too many active tasks. [Limit: {ACTIVE_COUNT}/{MAX_ACTIVE}]",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

                    var playerRank = GetPlayerOrderRank(order.Id);
                    if (playerRank < offer.RequiredRank) return false;

                    int maxActive = GetMaxActiveQuestsForRank(playerRank);
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    return activeQuests.Count >= maxActive;
                },
                null
            );

            // Scelta 3: Torna alla Bacheca
            starter.AddPlayerLine(
                "bko_inspect_back",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_board_menu",
                "{=bko_inspect_back_txt}Let me examine the other tasks on the board.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_accepted_resp",
                "bko_preceptor_accepted_resp",
                "close_window",
                "{=bko_inspect_accepted}Good. Return to report when the task is done, {PLAYER_TITLE}.",
                () => _lastQuestAcceptSuccess,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_accept_failed_resp",
                "bko_preceptor_accepted_resp",
                "bko_preceptor_board_menu",
                "{=bko_inspect_accept_failed}This task cannot be undertaken at this time: {BKO_ACCEPT_FAIL_REASON}",
                () => !_lastQuestAcceptSuccess,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_limit_resp",
                "bko_preceptor_limit_resp",
                "bko_preceptor_board_menu",
                "{=bko_inspect_limit_resp}You already bear {ACTIVE_COUNT} active tasks (maximum {MAX_ACTIVE} for a {ORDER_RANK}). Complete them before taking another.",
                null,
                null
            );

            // ==========================================
            // Menu Revisione Quest Attive
            // ==========================================
            starter.AddDialogLine(
                "bko_preceptor_active_list",
                "bko_preceptor_active_list",
                "bko_preceptor_active_choices",
                "{=bko_active_list_greeting}You have {ACTIVE_COUNT} active tasks for the chapter. Which do you wish to review?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    MBTextManager.SetTextVariable("ACTIVE_COUNT", activeQuests.Count.ToString());
                    for (int i = 0; i < 3; i++)
                    {
                        if (i < activeQuests.Count)
                        {
                            var q = activeQuests[i];
                            int days = Math.Max(1, (int)q.QuestDueTime.RemainingDaysFromNow);
                            MBTextManager.SetTextVariable($"BKO_ACTIVE_{i}_LABEL", BkoText.S("{=bko_active_slot_label}{TITLE} ({DAYS} days left)", ("TITLE", q.Title), ("DAYS", days)));
                        }
                        else
                        {
                            MBTextManager.SetTextVariable($"BKO_ACTIVE_{i}_LABEL", "");
                        }
                    }
                    return true;
                },
                null
            );

            starter.AddPlayerLine(
                "bko_active_slot_0",
                "bko_preceptor_active_choices",
                "bko_preceptor_inspect_active",
                "{BKO_ACTIVE_0_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return order != null && GetActiveOrderQuests(order.Id).Count > 0;
                },
                () => { _selectedActiveQuestIndex = 0; }
            );

            starter.AddPlayerLine(
                "bko_active_slot_1",
                "bko_preceptor_active_choices",
                "bko_preceptor_inspect_active",
                "{BKO_ACTIVE_1_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return order != null && GetActiveOrderQuests(order.Id).Count > 1;
                },
                () => { _selectedActiveQuestIndex = 1; }
            );

            starter.AddPlayerLine(
                "bko_active_slot_2",
                "bko_preceptor_active_choices",
                "bko_preceptor_inspect_active",
                "{BKO_ACTIVE_2_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return order != null && GetActiveOrderQuests(order.Id).Count > 2;
                },
                () => { _selectedActiveQuestIndex = 2; }
            );

            starter.AddPlayerLine(
                "bko_active_back",
                "bko_preceptor_active_choices",
                "bko_preceptor_board_menu",
                "{=bko_active_back}Return to previous duties.",
                null,
                null
            );

            // Ispezione Singola Quest Attiva
            starter.AddDialogLine(
                "bko_preceptor_inspect_active_text",
                "bko_preceptor_inspect_active",
                "bko_preceptor_active_inspect_choices",
                "{=bko_active_inspect_text}You are bound to '{BKO_ACTIVE_TITLE}'. Objective: {BKO_ACTIVE_DESC} ({BKO_ACTIVE_DAYS} days remaining). What news do you bring?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    if (_selectedActiveQuestIndex < 0 || _selectedActiveQuestIndex >= activeQuests.Count) return false;

                    var quest = activeQuests[_selectedActiveQuestIndex];
                    MBTextManager.SetTextVariable("BKO_ACTIVE_TITLE", quest.Title);
                    MBTextManager.SetTextVariable("BKO_ACTIVE_DESC", quest.CustomDescription);
                    int days = Math.Max(1, (int)quest.QuestDueTime.RemainingDaysFromNow);
                    MBTextManager.SetTextVariable("BKO_ACTIVE_DAYS", days.ToString());
                    return true;
                },
                null
            );

            starter.AddPlayerLine(
                "bko_active_inspect_turnin",
                "bko_preceptor_active_inspect_choices",
                "bko_quest_ready_player_choice",
                "{=bko_active_inspect_turnin_txt}The objective is fulfilled. I hereby report its completion to receive my reward.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    if (_selectedActiveQuestIndex >= 0 && _selectedActiveQuestIndex < activeQuests.Count)
                    {
                        var quest = activeQuests[_selectedActiveQuestIndex];
                        if (quest.IsObjectiveCompleted)
                        {
                            _selectedQuestForTurnIn = quest.StringId;
                            MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                            return true;
                        }
                    }
                    return false;
                },
                null
            );

            starter.AddPlayerLine(
                "bko_active_continue",
                "bko_preceptor_active_inspect_choices",
                "close_window",
                "{=bko_quest_continue_txt}The task will be finished, Preceptor.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_active_abandon",
                "bko_preceptor_active_inspect_choices",
                "bko_quest_abandon_resp",
                "{=bko_quest_abandon_txt}I cannot complete this task: I ask to be released from it. [Penalty: -3 relation]",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        var activeQuests = GetActiveOrderQuests(order.Id);
                        if (_selectedActiveQuestIndex >= 0 && _selectedActiveQuestIndex < activeQuests.Count)
                        {
                            var quest = activeQuests[_selectedActiveQuestIndex];
                            ChangeOrderRelation(order, -3);
                            quest.CompleteQuestWithCancel();
                            UpdatePreceptorDialogVariables(order);
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_abandon_resp",
                "bko_quest_abandon_resp",
                "close_window",
                "{=bko_quest_abandoned_txt}A pity. We will find another champion for this task, {PLAYER_TITLE}.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_active_back_to_list",
                "bko_preceptor_active_inspect_choices",
                "bko_preceptor_active_list",
                "{=bko_active_back_to_list}Let me review the other tasks.",
                null,
                null
            );

            // Opzione 4: Compiti Generali & Progressione Ranghi
            starter.AddPlayerLine(
                "bko_preceptor_ask_tasks",
                "bko_preceptor_options",
                "bko_preceptor_tasks_resp",
                "{=bko_dialog_tasks}What deeds grant standing and rank within {ORDER_NAME}?",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_tasks_resp",
                "bko_preceptor_tasks_resp",
                "bko_preceptor_options",
                "{=bko_dialog_tasks_resp}Chapter tasks are the main path: outsiders earn gold and our esteem (+1 to +3 relation), members earn rank points. Tournaments and victories in battle count too. Advancing through the 5 ranks opens the armory and larger recruitment quotas.",
                null,
                null
            );

            // Opzione 5: Congedo
            starter.AddPlayerLine(
                "bko_preceptor_leave",
                "bko_preceptor_options",
                "close_window",
                "{=bko_dialog_leave}Farewell, Preceptor.",
                null,
                null
            );

            // Saluto cerimoniale delle Guardie dell'Ordine nella Sala Capitolare 3D
            starter.AddDialogLine(
                "bko_knight_guard_start",
                "start",
                "close_window",
                "{=bko_knight_guard_speech}Honor to you, {PLAYER_TITLE}. {ORDER_NAME} watches over this hall.",
                () =>
                {
                    if (CampaignMission.Current?.Location == null) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;

                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order != null && order.Troops.Any(t => t.Id == character.StringId))
                    {
                        MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
                        MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                        return true;
                    }
                    if (character.StringId == "steel_lily_knight")
                    {
                        MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
                        MBTextManager.SetTextVariable("ORDER_NAME", new TextObject("{=bko_generic_order_name}The Knighthood Order"));
                        return true;
                    }
                    return false;
                },
                null,
                105
            );

            // ==========================================
            // Dialogo Pattuglia del Capitolo su Mappa
            // ==========================================
            starter.AddDialogLine(
                "bko_patrol_start",
                "start",
                "bko_patrol_options",
                "{=bko_patrol_greet}Halt! Who goes there... Greetings, {PLAYER_TITLE}. We patrol the lands of {SETTLEMENT_NAME} for {ORDER_NAME}. Do you have orders for us?",
                conversation_order_patrol_start_on_condition,
                null,
                120
            );

            // Opzione 1: Rapporto Minacce & Covi
            starter.AddPlayerLine(
                "bko_patrol_threats",
                "bko_patrol_options",
                "bko_patrol_threats_response",
                "{=bko_patrol_threats_q}Report: have you spotted enemies or outlaw hideouts?",
                null,
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsChapterPatrol(party, out var settlement, out _, out var order) && settlement != null)
                    {
                        bool hideoutNear = IsThereHideoutNearSettlement(settlement);
                        if (hideoutNear)
                        {
                            MBTextManager.SetTextVariable("BKO_PATROL_REPORT_TEXT", BkoText.S("{=bko_patrol_report_hideout}There are bandit hideouts nearby: they ambush travelers on the trade roads. We drive them back, but only storming the hideout would root them out."));
                        }
                        else
                        {
                            string title = Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord");
                            MBTextManager.SetTextVariable("BKO_PATROL_REPORT_TEXT", BkoText.S("{=bko_patrol_report_clear}The lands of {SETTLEMENT_NAME} are secure: no bandit dares challenge our lances, {PLAYER_TITLE}.", ("SETTLEMENT_NAME", settlement.Name), ("PLAYER_TITLE", title)));
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_threats_response",
                "bko_patrol_threats_response",
                "bko_patrol_options",
                "{=bko_patrol_threats_ans}{BKO_PATROL_REPORT_TEXT}",
                null,
                null
            );

            // Opzione 3A: Ordine Tattico di Scorta (Richiede Knight Commander+, stessa fazione, cap 1 pattuglia)
            starter.AddPlayerLine(
                "bko_patrol_order_escort",
                "bko_patrol_options",
                "bko_patrol_order_escort_check",
                "{=bko_patrol_order_escort_txt}Form up with my company and escort us. (Knight Commander+)",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out var patrolData, out var order) || order == null || party == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank >= 4 && !IsPatrolEscortingPlayer(party, patrolData);
                },
                null
            );

            starter.AddDialogLine(
                "bko_patrol_order_escort_wrong_faction",
                "bko_patrol_order_escort_check",
                "bko_patrol_options",
                "{=bko_patrol_order_escort_wrong_faction_ans}With respect, Commander, our chapter answers to {FACTION_NAME}: we cannot march under another banner.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out var settlement, out _, out _) || settlement == null) return false;
                    if (settlement.MapFaction == Hero.MainHero?.MapFaction) return false;
                    MBTextManager.SetTextVariable("FACTION_NAME", settlement.MapFaction?.Name ?? settlement.Name);
                    return true;
                },
                null,
                120
            );

            starter.AddDialogLine(
                "bko_patrol_order_escort_cap",
                "bko_patrol_order_escort_check",
                "bko_patrol_options",
                "{=bko_patrol_order_escort_cap_ans}Commander, the vanguard of {ESCORT_SETTLEMENT} is already riding at your side. Order discipline allows only one chapter patrol to escort you at a time.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party == null) return false;
                    if (!TryGetEscortingPatrolSettlement(party, out var otherSettlement) || otherSettlement == null) return false;
                    MBTextManager.SetTextVariable("ESCORT_SETTLEMENT", otherSettlement.Name);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_patrol_order_escort_resp",
                "bko_patrol_order_escort_check",
                "bko_patrol_options",
                "{=bko_patrol_order_escort_done}At your command, Commander. We ride with you.",
                null,
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party != null)
                    {
                        if (IsChapterPatrol(party, out _, out var patrolData, out _) && patrolData != null)
                        {
                            patrolData.PatrolState = ChapterPatrolState.Escorting;
                            patrolData.RespondingToPartyId = null;
                        }
                        party.SetMoveEscortParty(MobileParty.MainParty, MobileParty.NavigationType.Default, false);
                        party.RecalculateShortTermBehavior();
                    }
                },
                100
            );

            // Opzione 3B: Ordine Tattico di Ripresa Pattugliamento (Richiede Knight Commander+ e sta attualmente scortando)
            starter.AddPlayerLine(
                "bko_patrol_order_resume",
                "bko_patrol_options",
                "bko_patrol_order_resume_resp",
                "{=bko_patrol_order_resume_txt}Break off the escort and resume your patrol around {SETTLEMENT_NAME}.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out var patrolData, out var order) || order == null || party == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank >= 4 && IsPatrolEscortingPlayer(party, patrolData);
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party != null && IsChapterPatrol(party, out var settlement, out var patrolData, out _) && settlement != null)
                    {
                        if (patrolData != null)
                        {
                            patrolData.PatrolState = ChapterPatrolState.OnPatrol;
                            patrolData.RespondingToPartyId = null;
                        }
                        party.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                        party.RecalculateShortTermBehavior();
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_order_resume_resp",
                "bko_patrol_order_resume_resp",
                "bko_patrol_options",
                "{=bko_patrol_order_resume_done}Understood. We return to our watch over {SETTLEMENT_NAME}.",
                null,
                null
            );

            // Opzione 3C: Spiegazione autorizzazione ordini tattici (Se il rango è inferiore a Knight Commander)
            starter.AddPlayerLine(
                "bko_patrol_order_locked",
                "bko_patrol_options",
                "bko_patrol_order_locked_resp",
                "{=bko_patrol_order_locked_txt}I wish to give orders to your patrol.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out _, out var order) || order == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank < 4;
                },
                null
            );

            starter.AddDialogLine(
                "bko_patrol_order_locked_resp",
                "bko_patrol_order_locked_resp",
                "bko_patrol_options",
                "{=bko_patrol_order_locked_ans}With respect, {PLAYER_TITLE}: we answer to the chapter's authority. Only a Knight Commander (Rank 4 or higher) can direct us.",
                null,
                null
            );

            // Opzione 3: Congedo
            starter.AddPlayerLine(
                "bko_patrol_leave",
                "bko_patrol_options",
                "close_window",
                "{=bko_patrol_leave_q}Keep the roads safe. Farewell.",
                null,
                () =>
                {
                    if (PlayerEncounter.Current != null)
                    {
                        PlayerEncounter.LeaveEncounter = true;
                    }
                }
            );

            // ==========================================
            // Dialogo Ordini Erranti (Roaming / Landless)
            // ==========================================
            starter.AddDialogLine(
                "bko_roaming_start",
                "start",
                "bko_roaming_options",
                "{=bko_roaming_greet}Halt, traveler. We are errant brothers of {ORDER_NAME}, seeking trials and glory. ({GRANDMASTER_NAME}: {ORDER_RELATION}). What brings you across our path?",
                conversation_roaming_order_start_on_condition,
                null,
                115
            );

            starter.AddPlayerLine(
                "bko_roaming_ask_quest",
                "bko_roaming_options",
                "bko_roaming_quest_resp",
                "{=bko_roaming_quest_q}Tell me about your errant company.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_roaming_quest_resp",
                "bko_roaming_quest_resp",
                "bko_roaming_options",
                "{=bko_roaming_quest_ans}We swear fealty to no king: we roam the wilds to punish outlaws and uphold our vows.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_roaming_ask_grandmaster",
                "bko_roaming_options",
                "bko_roaming_grandmaster_resp",
                "{=bko_roaming_gm_q}Where can I find {GRANDMASTER_NAME}?",
                conversation_roaming_ask_grandmaster_on_condition,
                null
            );

            starter.AddDialogLine(
                "bko_roaming_grandmaster_resp",
                "bko_roaming_grandmaster_resp",
                "bko_roaming_options",
                "{=bko_roaming_gm_ans}{GRANDMASTER_NAME} resides in {GRANDMASTER_LOCATION}. You must travel there for an audience.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_roaming_leave",
                "bko_roaming_options",
                "close_window",
                "{=bko_roaming_leave_q}Good hunting. Farewell.",
                null,
                () =>
                {
                    if (PlayerEncounter.Current != null)
                    {
                        PlayerEncounter.LeaveEncounter = true;
                    }
                }
            );

            // ==========================================
            // Dialogo Gran Maestro (Lord's Hall / Udienza)
            // ==========================================
            starter.AddDialogLine(
                "bko_grandmaster_start",
                "start",
                "bko_grandmaster_options",
                "{=!}{BKO_GM_GREETING}",
                conversation_grandmaster_start_on_condition,
                null,
                120
            );

            // Opzione di congedo immediato se il giocatore e bandito dall'Ordine
            starter.AddPlayerLine(
                "bko_gm_banned_leave",
                "bko_grandmaster_options",
                "close_window",
                "{=bko_gm_banned_leave_txt}I will leave.",
                () => _conversationGrandmasterOrder != null && IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );

            // Investitura Rango 4 -> 5: La Schiera Consacrata
            starter.AddPlayerLine(
                "bko_gm_trial_4_5",
                "bko_grandmaster_options",
                "bko_trial_4_5_check",
                "{=bko_trial_4_5_q}Grandmaster, I ask to lead the Consecrated Host to be proclaimed High Paladin.",
                () =>
                {
                    if (_conversationGrandmasterOrder == null || !IsMember(_conversationGrandmasterOrder.Id)) return false;
                    bool alreadyOnTrial = GetActiveOrderQuests(_conversationGrandmasterOrder.Id).Any(q => q.QuestType == OrderQuestType.HighPaladinTrial);
                    return GetPlayerProgressionRank(_conversationGrandmasterOrder.Id) == 4 &&
                           GetOrderRankPoints(_conversationGrandmasterOrder.Id) >= 520 &&
                           !alreadyOnTrial;
                },
                null
            );

            starter.AddDialogLine(
                "bko_gm_trial_4_5_busy",
                "bko_trial_4_5_check",
                "bko_grandmaster_options",
                "{=bko_trial_active_quest_block}Before facing an Investiture Trial, you must complete your currently active Order task.",
                () => _conversationGrandmasterOrder != null && GetActiveOrderQuest(_conversationGrandmasterOrder.Id) != null,
                null,
                120
            );

            starter.AddDialogLine(
                "bko_gm_trial_4_5_need_troops",
                "bko_trial_4_5_check",
                "bko_grandmaster_options",
                "{=bko_trial_need_troops_txt}To undertake this trial you must lead at least {REQUIRED_TROOPS} brothers of {ORDER_NAME} in your party. You currently have {CURRENT_TROOPS}: you still need {MISSING_TROOPS} more.",
                () =>
                {
                    if (_conversationGrandmasterOrder == null) return false;
                    int current = KnighthoodOrderQuest.CountOrderTroopsInMainParty(_conversationGrandmasterOrder);
                    int required = KnighthoodOrderQuest.HighPaladinTrialMinOrderTroops;
                    if (current >= required) return false;
                    MBTextManager.SetTextVariable("ORDER_NAME", _conversationGrandmasterOrder.Name);
                    MBTextManager.SetTextVariable("CURRENT_TROOPS", current);
                    MBTextManager.SetTextVariable("REQUIRED_TROOPS", required);
                    MBTextManager.SetTextVariable("MISSING_TROOPS", required - current);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_trial_4_5_desc",
                "bko_trial_4_5_check",
                "bko_trial_4_5_choices",
                "{=bko_trial_4_5_desc_txt}The mantle of High Paladin demands the supreme trial. Our rival's Grand Champion's Host marches near: you have assembled your Consecrated Host — face and defeat them in open battle. Only in victory shall our sacred relic crown your brow. Do you accept the trial?",
                null,
                null,
                100
            );

            starter.AddPlayerLine(
                "bko_trial_4_5_accept",
                "bko_trial_4_5_choices",
                "close_window",
                "{=bko_trial_4_5_accept_txt}For the honor of the Order, I will lead the Consecrated Host to victory.",
                null,
                () =>
                {
                    if (_conversationGrandmasterOrder != null)
                    {
                        var settlement = Settlement.CurrentSettlement ?? Hero.MainHero?.CurrentSettlement ?? (Settlement.Find(_conversationGrandmasterOrder.GrandmasterSettlementId) ?? Settlement.All.FirstOrDefault(s => s.IsTown));
                        if (settlement != null)
                        {
                            StartHighPaladinTrialQuest(settlement, _conversationGrandmasterOrder);
                        }
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_trial_4_5_decline",
                "bko_trial_4_5_choices",
                "bko_grandmaster_options",
                "{=bko_trial_4_5_decline_txt}I must muster more brothers before daring such a feat.",
                null,
                null
            );

            // Uscita Volontaria e Bando Permanente (Gran Maestro)
            starter.AddPlayerLine(
                "bko_gm_leave_order",
                "bko_grandmaster_options",
                "bko_gm_leave_order_warn",
                "{=bko_leave_order_gm_q}Grandmaster, I intend to lay down my mantle and leave the Order.",
                () => _conversationGrandmasterOrder != null && IsMember(_conversationGrandmasterOrder.Id),
                null
            );

            starter.AddDialogLine(
                "bko_gm_leave_order_warn",
                "bko_gm_leave_order_warn",
                "bko_gm_leave_order_choices",
                "{=bko_leave_order_gm_warn_txt}Whoever breaks the sacred bond with me will never find forgiveness. You will be permanently banished, scorned across Calradia, and stripped of all honor. Is this your irrevocable will?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_leave_order_confirm",
                "bko_gm_leave_order_choices",
                "close_window",
                "{=bko_leave_order_confirm_txt}Yes, I renounce my vows and leave the Order forever.",
                null,
                () =>
                {
                    if (_conversationGrandmasterOrder != null)
                    {
                        LeaveOrderWithPermanentBan(_conversationGrandmasterOrder);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_gm_leave_order_cancel",
                "bko_gm_leave_order_choices",
                "bko_grandmaster_options",
                "{=bko_leave_order_cancel_txt}I spoke rashly. My vows stand firm.",
                null,
                null
            );

            // Opzione 1: Riconciliazione Diplomatica (Se relazione negativa)
            starter.AddPlayerLine(
                "bko_gm_reconcile_start",
                "bko_grandmaster_options",
                "bko_gm_reconcile_demand",
                "{=bko_gm_reconcile_q}I am here to make amends for my wrongs against {ORDER_NAME}.",
                () => conversation_gm_reconcile_on_condition() && !IsBannedFromOrder(_conversationGrandmasterOrder?.Id ?? ""),
                null
            );

            starter.AddDialogLine(
                "bko_gm_reconcile_demand",
                "bko_gm_reconcile_demand",
                "bko_gm_reconcile_choices",
                "{=bko_gm_reconcile_demand_txt}The order's honor is not bought cheaply, {PLAYER_NAME}. To return to neutral standing with our chapters you will pay {ATONEMENT_COST} gold to our treasury. Do you accept?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_reconcile_accept",
                "bko_gm_reconcile_choices",
                "bko_gm_reconcile_done",
                "{=bko_gm_reconcile_accept_txt}Here is the gold ({ATONEMENT_COST}{GOLD_ICON}). May our past enmities be forgotten.",
                conversation_gm_can_afford_reconcile,
                conversation_gm_pay_reconcile_on_consequence
            );

            starter.AddDialogLine(
                "bko_gm_reconcile_done",
                "bko_gm_reconcile_done",
                "bko_grandmaster_options",
                "{=bko_gm_reconcile_done_txt}The offering is accepted: your standing returns to neutral and the chapters open their doors to you again.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_reconcile_cant_afford",
                "bko_gm_reconcile_choices",
                "close_window",
                "{=bko_gm_reconcile_broke_txt}I do not carry enough gold. [Requires {ATONEMENT_COST} gold]",
                conversation_gm_cannot_afford_reconcile,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_reconcile_decline",
                "bko_gm_reconcile_choices",
                "close_window",
                "{=bko_gm_reconcile_decline_txt}I must think before parting with such a sum.",
                null,
                null
            );

            // Opzione 2: Dottrina e Storia
            starter.AddPlayerLine(
                "bko_gm_ask_doctrine",
                "bko_grandmaster_options",
                "bko_gm_doctrine_resp",
                "{=bko_dialog_lore}Tell me of the doctrine and duties of {ORDER_NAME}.",
                () => _conversationGrandmasterOrder != null && !IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );

            starter.AddDialogLine(
                "bko_gm_doctrine_resp",
                "bko_gm_doctrine_resp",
                "bko_grandmaster_options",
                "{=bko_gm_doctrine_resp_txt}\"{ORDER_DOCTRINE_DESC}\" As Grandmaster, I see that our brothers uphold these vows across Calradia.",
                null,
                null
            );

            // Opzione 3: Stato dell'Ordine nel regno
            starter.AddPlayerLine(
                "bko_gm_ask_status",
                "bko_grandmaster_options",
                "bko_gm_status_resp",
                "{=bko_gm_ask_status_q}How fares our Order across Calradia?",
                () => _conversationGrandmasterOrder != null && !IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );

            starter.AddDialogLine(
                "bko_gm_status_resp",
                "bko_gm_status_resp",
                "bko_grandmaster_options",
                "{=bko_gm_status_resp_txt}{ORDER_NAME} maintains {CHAPTER_COUNT} chapters and fields {ERRANT_COUNT} errant companies across the realm.",
                conversation_gm_status_on_condition,
                null
            );

            // Opzione 4: Congedo
            starter.AddPlayerLine(
                "bko_gm_leave",
                "bko_grandmaster_options",
                "close_window",
                "{=bko_gm_leave_q}Thank you for the audience, Grandmaster. Farewell.",
                () => _conversationGrandmasterOrder != null && !IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );
        }

        private bool conversation_preceptor_feudal_decision_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            if (character == null) return false;

            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
            if (settlement == null || settlement.OwnerClan != Clan.PlayerClan) return false;

            var data = GetChapterData(settlement);
            if (data == null || !data.IsAwaitingPlayerDecision) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                || character.StringId == "steel_lily_preceptor";

            if (isPreceptor)
            {
                UpdatePreceptorDialogVariables(order);
                MBTextManager.SetTextVariable("SETTLEMENT_NAME", settlement.Name);
                MBTextManager.SetTextVariable("PLAYER_NAME", Hero.MainHero.Name);
                return true;
            }

            return false;
        }

        private void conversation_preceptor_decision_confirm_on_consequence()
        {
            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
            if (settlement != null)
            {
                ConfirmChapterCharter(settlement);
            }
        }

        private void conversation_preceptor_decision_expel_on_consequence()
        {
            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
            if (settlement != null)
            {
                ExpelChapter(settlement, true);
                _returnToSettlementAfterConversation = true;
            }
        }

        private bool conversation_preceptor_investiture_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            if (character == null) return false;

            var settlement = Settlement.CurrentSettlement;
            if (settlement == null) return false;

            var data = GetChapterData(settlement);
            if (data == null) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                || character.StringId == "steel_lily_preceptor";

            if (isPreceptor)
            {
                var rank = GetPlayerOrderRank(order.Id);
                int celebrated = _celebratedRanks.TryGetValue(order.Id, out int val) ? val : 0;

                if (rank > 0 && rank > celebrated)
                {
                    UpdatePreceptorDialogVariables(order);
                    string heroName = Hero.MainHero.Name.ToString();
                    string speech = rank switch
                    {
                        1 => BkoText.S("{=bko_investiture_speech_1}Greetings, {HERO_NAME}. Your service to {ORDER_NAME} has convinced the chapter: from today you are a Novice of the order. Serve with discipline and honor.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        2 => BkoText.S("{=bko_investiture_speech_2}The chapter recognizes your service, {HERO_NAME}. From today you are a Lay Brother of {ORDER_NAME}.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        3 => BkoText.S("{=bko_investiture_speech_3}Kneel, {HERO_NAME}. You have proven worthy: rise a Knight Brother of {ORDER_NAME}. The chapter armory is open to you, and our knights will answer your call.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        4 => BkoText.S("{=bko_investiture_speech_4}The chapter recognizes your command, {HERO_NAME}. We invest you as Knight Commander of {ORDER_NAME}: our patrols will answer to your orders.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        5 => BkoText.S("{=bko_investiture_speech_5}By acclamation of all chapters, we proclaim you High Paladin of {ORDER_NAME}, {HERO_NAME}. You are the order's foremost martial champion.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        _ => BkoText.S("{=bko_investiture_speech_default}We honor your new rank within {ORDER_NAME}.", ("ORDER_NAME", order.Name))
                    };
                    MBTextManager.SetTextVariable("INVESTITURE_SPEECH", speech);
                    return true;
                }
            }

            return false;
        }

        private void conversation_preceptor_investiture_on_consequence()
        {
            var settlement = Settlement.CurrentSettlement;
            var order = GetChapterOrder(settlement);
            if (order == null) return;

            var rank = GetPlayerOrderRank(order.Id);
            _celebratedRanks[order.Id] = rank;

            float renownGain = rank switch
            {
                >= 1 and < 4 => 5f,
                >= 4 and < 8 => 15f,
                >= 8 and < 10 => 30f,
                10 => 60f,
                _ => 5f
            };

            GainRenownAction.Apply(Hero.MainHero, renownGain, false);
            MobileParty.MainParty.RecentEventsMorale += 5f;

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("{=bko_msg_investiture_complete}[Knighthood Orders] You have been invested as {RANK_TITLE} of {ORDER_NAME} (+{RENOWN} renown, +5 morale).",
                    ("RANK_TITLE", GetRankTitle(rank)), ("ORDER_NAME", order.Name), ("RENOWN", renownGain.ToString("F0"))),
                Color.FromUint(0xFFFFD700)));
        }

        private bool conversation_preceptor_start_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            if (character == null) return false;

            var settlement = Settlement.CurrentSettlement;
            if (settlement == null) return false;

            var data = GetChapterData(settlement);
            if (data == null) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                || character.StringId == "steel_lily_preceptor";

            if (isPreceptor)
            {
                UpdatePreceptorDialogVariables(order);
                return true;
            }

            return false;
        }

        private void UpdatePreceptorDialogVariables(KnighthoodOrder order)
        {
            var rank = GetPlayerOrderRank(order.Id);
            var gm = GetOrCreateGrandmaster(order);
            int progressionRank = GetPlayerProgressionRank(order.Id);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
            MBTextManager.SetTextVariable("ORDER_PROGRESS_TEXT", GetOrderProgressText(order.Id, progressionRank));
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm?.Name ?? new TextObject(order.GrandmasterName));
            MBTextManager.SetTextVariable("ORDER_RELATION", GetOrderRelation(order).ToString());
            MBTextManager.SetTextVariable("ORDER_DOCTRINE_DESC", order.Description);

            var gmName = gm?.Name ?? new TextObject(order.GrandmasterName);
            string statusSummary = IsMember(order.Id)
                ? BkoText.S("{=bko_preceptor_status_member}Rank: {RANK_TITLE} (Rank {RANK_NUM}) · {PROGRESS} · Relation with {GM_NAME}: {REL}",
                    ("RANK_TITLE", GetRankTitle(rank)), ("RANK_NUM", progressionRank), ("PROGRESS", GetOrderProgressText(order.Id, progressionRank)), ("GM_NAME", gmName), ("REL", GetOrderRelation(order)))
                : BkoText.S("{=bko_preceptor_status_outsider}Relation with {GM_NAME}: {REL} (Outsider)",
                    ("GM_NAME", gmName), ("REL", GetOrderRelation(order)));
            MBTextManager.SetTextVariable("BKO_PRECEPTOR_STATUS_SUMMARY", statusSummary);
        }

        private static void ShowRequisitionFailure(string reason)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] {reason}", Color.FromUint(0xFFFF6666)));
        }

        private string GetOrderProgressText(string orderId, int rank)
        {
            if (rank < 1) return BkoText.S("{=bko_progress_not_sworn}Not sworn");

            int points = GetOrderRankPoints(orderId);
            var progression = KnighthoodOrderManager.Instance.Progression;
            if (rank >= 5 || !progression.TryGetValue(rank + 1, out var nextRank))
            {
                return BkoText.S("{=bko_progress_max}Rank {RANK}/5 — {POINTS} points (maximum)", ("RANK", rank), ("POINTS", points));
            }

            return BkoText.S("{=bko_progress_points}Rank {RANK}/5 — {POINTS}/{REQ} points", ("RANK", rank), ("POINTS", points), ("REQ", nextRank.RankPointsRequired));
        }

        private string GetWeeklyFavorStatusText(string orderId, int rank)
        {
            return string.Empty;
        }

        private bool conversation_order_patrol_start_on_condition()
        {
            if (MobileParty.ConversationParty == null) return false;
            if (!IsChapterPatrol(MobileParty.ConversationParty, out var settlement, out var data, out var order) || settlement == null || order == null)
            {
                return false;
            }

            var rank = GetPlayerOrderRank(order.Id);
            CharacterObject? bulwark = (order.Troops.Count > 0) ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id) : MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
            CharacterObject? knight = (order.Troops.Count > 1) ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id) : MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");

            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("SETTLEMENT_NAME", settlement.Name);
            MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
            MBTextManager.SetTextVariable("ORDER_BULWARK_NAME", bulwark?.Name ?? new TextObject("{=bko_default_squire_name}Squire"));
            MBTextManager.SetTextVariable("ORDER_KNIGHT_NAME", knight?.Name ?? new TextObject("{=bko_default_knight_name}Knight"));
            return true;
        }

        private bool conversation_roaming_order_start_on_condition()
        {
            if (MobileParty.ConversationParty == null) return false;
            if (!IsRoamingOrderParty(MobileParty.ConversationParty, out var order) || order == null)
            {
                return false;
            }

            var gm = GetOrCreateGrandmaster(order);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm?.Name ?? new TextObject(order.GrandmasterName));
            MBTextManager.SetTextVariable("ORDER_RELATION", GetOrderRelation(order).ToString());
            return true;
        }

        private bool conversation_roaming_ask_grandmaster_on_condition()
        {
            var party = MobileParty.ConversationParty;
            if (!IsRoamingOrderParty(party, out var order) || order == null) return false;

            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return false;

            Settlement? residence = gm.CurrentSettlement ?? gm.HomeSettlement
                ?? Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
            if (residence == null) return false;

            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_LOCATION", residence.Name);
            return true;
        }

        private bool conversation_preceptor_ask_grandmaster_on_condition()
        {
            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero?.CurrentSettlement;
            var order = settlement != null ? GetChapterOrder(settlement) : null;
            if (order == null || order.IsCustomPlayerOrder) return false;

            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return false;

            Settlement? residence = gm.CurrentSettlement ?? gm.HomeSettlement
                ?? Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
            if (residence == null) return false;

            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_LOCATION", residence.Name);

            if (settlement != null && residence == settlement)
            {
                MBTextManager.SetTextVariable("BKO_PRECEPTOR_GM_LOCATION_TEXT",
                    BkoText.S("bko_preceptor_gm_here", "{GRANDMASTER_NAME} is here, in {GRANDMASTER_LOCATION}: you may request an audience directly.",
                        ("GRANDMASTER_NAME", gm.Name), ("GRANDMASTER_LOCATION", residence.Name)));
            }
            else
            {
                MBTextManager.SetTextVariable("BKO_PRECEPTOR_GM_LOCATION_TEXT",
                    BkoText.S("bko_preceptor_gm_elsewhere", "{GRANDMASTER_NAME} resides in {GRANDMASTER_LOCATION}: that is where the order is led from.",
                        ("GRANDMASTER_NAME", gm.Name), ("GRANDMASTER_LOCATION", residence.Name)));
            }

            return true;
        }

        #endregion

        #region Grandmaster Dialogue System

        public bool IsGrandmaster(Hero? hero, out KnighthoodOrder? order)
        {
            order = null;
            if (hero == null) return false;

            foreach (var o in KnighthoodOrderManager.Instance.Orders)
            {
                Hero? gm = GetRegisteredGrandmaster(o);
                if (gm != null && gm == hero)
                {
                    order = o;
                    return true;
                }
            }
            return false;
        }

        private bool conversation_grandmaster_start_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            var hero = character?.HeroObject;
            if (hero == null) return false;

            if (!IsGrandmaster(hero, out KnighthoodOrder? order) || order == null) return false;

            _conversationGrandmasterOrder = order;
            int relation = GetOrderRelation(order);
            _conversationGrandmasterAtonementCost = Math.Max(2000, Math.Abs(relation) * 600);

            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", hero.Name);
            MBTextManager.SetTextVariable("ORDER_RELATION", relation.ToString());
            MBTextManager.SetTextVariable("ATONEMENT_COST", _conversationGrandmasterAtonementCost.ToString("N0"));
            MBTextManager.SetTextVariable("PLAYER_NAME", Hero.MainHero?.Name ?? new TextObject("Traveler"));
            MBTextManager.SetTextVariable("ORDER_DOCTRINE_DESC", order.Description);

            bool isMember = IsMember(order.Id);
            int rank = isMember ? GetPlayerProgressionRank(order.Id) : 0;
            MBTextManager.SetTextVariable("RANK_TITLE", GetRankTitle(rank));

            if (IsBannedFromOrder(order.Id))
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_banned",
                    "You have betrayed your vows and broken your bond with {ORDER_NAME}, oathbreaker. There is neither redemption nor audience for one who casts our mantle into the mud. Begone!",
                    ("ORDER_NAME", order.Name)));
            }
            else if (relation < 0)
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_negative",
                    "Your name is in disgrace with {ORDER_NAME}, {PLAYER_NAME} (relation: {ORDER_RELATION}). Our chapters will deny you every service until you make amends.",
                    ("ORDER_NAME", order.Name),
                    ("PLAYER_NAME", Hero.MainHero?.Name ?? new TextObject("Traveler")),
                    ("ORDER_RELATION", relation)));
            }
            else if (isMember)
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_member",
                    "Greetings, {RANK_TITLE} {PLAYER_NAME}. What brings you before {ORDER_NAME}?",
                    ("RANK_TITLE", GetRankTitle(rank)),
                    ("PLAYER_NAME", Hero.MainHero?.Name ?? new TextObject("Traveler")),
                    ("ORDER_NAME", order.Name)));
            }
            else
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_outsider",
                    "Greetings, traveler. I am {GRANDMASTER_NAME}, at the head of {ORDER_NAME}. What brings you to us?",
                    ("GRANDMASTER_NAME", hero.Name),
                    ("ORDER_NAME", order.Name)));
            }

            return true;
        }

        private bool conversation_gm_reconcile_on_condition()
        {
            if (_conversationGrandmasterOrder == null) return false;
            return GetOrderRelation(_conversationGrandmasterOrder) < 0;
        }

        private bool conversation_gm_can_afford_reconcile()
        {
            return (Hero.MainHero?.Gold ?? 0) >= _conversationGrandmasterAtonementCost;
        }

        private bool conversation_gm_cannot_afford_reconcile()
        {
            return (Hero.MainHero?.Gold ?? 0) < _conversationGrandmasterAtonementCost;
        }

        private void conversation_gm_pay_reconcile_on_consequence()
        {
            if (_conversationGrandmasterOrder == null || Hero.MainHero == null) return;
            if (Hero.MainHero.Gold < _conversationGrandmasterAtonementCost) return;

            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, _conversationGrandmasterAtonementCost, true);
            SetOrderRelation(_conversationGrandmasterOrder, 0);

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_gm_reconcile_msg_success",
                    "[Knighthood Orders] Restitution accepted. Your standing with {ORDER_NAME} has been restored to Neutral (0). Chapter services are resumed.",
                    ("ORDER_NAME", _conversationGrandmasterOrder.Name)),
                Color.FromUint(0xFF33CC33)));

            // Re-update variables for greetings
            int relation = GetOrderRelation(_conversationGrandmasterOrder);
            MBTextManager.SetTextVariable("ORDER_RELATION", relation.ToString());
        }

        private bool conversation_gm_status_on_condition()
        {
            if (_conversationGrandmasterOrder == null) return false;

            int chapterCount = _chapters.Values.Count(c => c.OrderId == _conversationGrandmasterOrder.Id);
            int errantCount = _roamingPartiesByOrder.TryGetValue(_conversationGrandmasterOrder.Id, out var parties)
                ? parties.Count
                : 0;

            MBTextManager.SetTextVariable("CHAPTER_COUNT", chapterCount.ToString());
            MBTextManager.SetTextVariable("ERRANT_COUNT", errantCount.ToString());
            return true;
        }

        #endregion
    }
}
