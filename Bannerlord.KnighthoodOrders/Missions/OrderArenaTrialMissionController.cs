using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.KnighthoodOrders.Missions
{
    public sealed class OrderArenaTrialMissionController : MissionLogic
    {
        private readonly KnighthoodOrder _order;
        private readonly List<CharacterObject> _opponents;
        private readonly Action<bool> _onCompletion;

        private Agent? _playerAgent;
        private Agent? _currentOpponentAgent;
        private int _currentRoundIndex;
        private bool _trialWon;
        private bool _completed;
        private float _waveTimer = -1f;
        private float _endTimer = -1f;

        private List<MatrixFrame> _spawnFrames = new();

        public OrderArenaTrialMissionController(KnighthoodOrder order, List<CharacterObject> opponents, Action<bool> onCompletion)
        {
            _order = order;
            _opponents = opponents;
            _onCompletion = onCompletion;
        }

        public override void AfterStart()
        {
            base.AfterStart();

            InitializeTeams();

            _spawnFrames = Mission.Scene.FindEntitiesWithTag("sp_arena")
                .Concat(Mission.Scene.FindEntitiesWithTag("sp_arena_respawn"))
                .Select(e => e.GetGlobalFrame())
                .ToList();

            MatrixFrame playerFrame = _spawnFrames.Count > 0
                ? _spawnFrames[MBRandom.RandomInt(_spawnFrames.Count)]
                : MatrixFrame.Identity;

            playerFrame.rotation.OrthonormalizeAccordingToForwardAndKeepUpAsZAxis();

            _playerAgent = SpawnPlayerAgent(playerFrame);

            SpawnOpponent(0);
        }

        public override void OnAfterMissionLoadingFinished()
        {
            base.OnAfterMissionLoadingFinished();
            Mission.OnInitialSpawnCompleted(BattleSideEnum.None);
        }

        private void InitializeTeams()
        {
            Mission.Teams.Add(BattleSideEnum.Defender, Hero.MainHero.MapFaction.Color, Hero.MainHero.MapFaction.Color2, null, true, false, true);
            Mission.Teams.Add(BattleSideEnum.Attacker, Hero.MainHero.MapFaction.Color2, Hero.MainHero.MapFaction.Color, null, true, false, true);
            Mission.PlayerTeam = Mission.DefenderTeam;
        }

        private Agent SpawnPlayerAgent(MatrixFrame frame)
        {
            CharacterObject playerChar = CharacterObject.PlayerCharacter;
            AgentBuildData buildData = new AgentBuildData(playerChar)
                .Team(Mission.PlayerTeam)
                .ClothingColor1(Mission.PlayerTeam.Color)
                .ClothingColor2(Mission.PlayerTeam.Color2)
                .InitialPosition(frame.origin);

            Vec2 dir = frame.rotation.f.AsVec2.Normalized();
            buildData.InitialDirection(dir)
                .NoHorses(true)
                .Equipment(Hero.MainHero.BattleEquipment)
                .TroopOrigin(new SimpleAgentOrigin(playerChar, -1, null, default))
                .Controller(AgentControllerType.Player);

            return Mission.SpawnAgent(buildData, false);
        }

        private void SpawnOpponent(int roundIndex)
        {
            if (roundIndex < 0 || roundIndex >= _opponents.Count) return;

            _currentRoundIndex = roundIndex;
            CharacterObject oppChar = _opponents[roundIndex];

            MatrixFrame oppFrame = GetOppositeSpawnFrame();
            oppFrame.rotation.OrthonormalizeAccordingToForwardAndKeepUpAsZAxis();

            AgentBuildData buildData = new AgentBuildData(oppChar)
                .Team(Mission.PlayerEnemyTeam)
                .ClothingColor1(Mission.PlayerEnemyTeam.Color)
                .ClothingColor2(Mission.PlayerEnemyTeam.Color2)
                .InitialPosition(oppFrame.origin);

            Vec2 dir = oppFrame.rotation.f.AsVec2.Normalized();
            buildData.InitialDirection(dir)
                .NoHorses(true)
                .Equipment(oppChar.FirstBattleEquipment)
                .TroopOrigin(new SimpleAgentOrigin(oppChar, -1, null, default))
                .Controller(AgentControllerType.AI);

            _currentOpponentAgent = Mission.SpawnAgent(buildData, false);
            if (_currentOpponentAgent.IsAIControlled)
            {
                _currentOpponentAgent.SetWatchState(Agent.WatchState.Alarmed);
            }

            string opponentTitle = roundIndex == 0 ? "Scudiero" : "Cavaliere";
            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_arena_round_start", "[Knighthood Orders] Round {ROUND}/3: scontro contro {OPPONENT}!",
                    ("ROUND", roundIndex + 1),
                    ("OPPONENT", oppChar.Name)),
                Color.FromUint(0xFFDD6600)));
        }

        private MatrixFrame GetOppositeSpawnFrame()
        {
            if (_spawnFrames.Count == 0) return MatrixFrame.Identity;
            if (_playerAgent == null) return _spawnFrames[0];

            Vec3 playerPos = _playerAgent.Position;
            float maxDist = -1f;
            MatrixFrame best = _spawnFrames[0];
            foreach (var frame in _spawnFrames)
            {
                float dist = frame.origin.DistanceSquared(playerPos);
                if (dist > maxDist)
                {
                    maxDist = dist;
                    best = frame;
                }
            }
            return best;
        }

        public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);

            if (_completed) return;

            if (affectedAgent == _playerAgent)
            {
                _trialWon = false;
                _endTimer = 3.0f;
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_arena_trial_failed", "[Knighthood Orders] Sei caduto nell'Arena. La prova d'investitura non è stata superata."),
                    Color.FromUint(0xFFFF3333)));
            }
            else if (affectedAgent == _currentOpponentAgent)
            {
                int completedRound = _currentRoundIndex + 1;
                if (completedRound < _opponents.Count)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_arena_round_won", "[Knighthood Orders] Round {ROUND}/3 superato! Preparati al prossimo avversario...",
                            ("ROUND", completedRound)),
                        Color.FromUint(0xFF33CC33)));
                    _waveTimer = 2.5f;
                }
                else
                {
                    _trialWon = true;
                    _endTimer = 3.0f;
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_arena_trial_won", "[Knighthood Orders] Prova delle Armi superata con onore! Tutti gli avversari sono stati sconfitti."),
                        Color.FromUint(0xFF33CC33)));
                }
            }
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);

            if (_waveTimer > 0f)
            {
                _waveTimer -= dt;
                if (_waveTimer <= 0f)
                {
                    _waveTimer = -1f;
                    SpawnOpponent(_currentRoundIndex + 1);
                }
            }

            if (_endTimer > 0f)
            {
                _endTimer -= dt;
                if (_endTimer <= 0f)
                {
                    _endTimer = -1f;
                    Mission.EndMission();
                }
            }
        }

        protected override void OnEndMission()
        {
            if (!_completed)
            {
                _completed = true;
                _onCompletion?.Invoke(_trialWon);
            }
            base.OnEndMission();
        }
    }
}
