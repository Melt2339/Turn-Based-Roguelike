using System;
using System.Collections;
using System.Linq;
using System.Text;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Rewards;
using TBR.Logic.Run;
using TBR.View.Battle;
using TBR.View.Data;
using TBR.View.Grid;
using TBR.View.Run;
using TBR.View.UI;
using TBR.View.Units;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TBR.View
{
    /// <summary>
    /// 전투 씬 진입점. 한 판(RunState)의 현재 칸을 보고 전투를 열거나 회복소 창을 띄운다.
    ///
    /// 저장: 칸이 바뀔 때만 저장한다 (전투 시작 전, 회복소 도착, 전투 결과·카드 선택·휴식 직후).
    /// 전투 도중에 끄면 그 전투를 처음부터 다시 한다. 판이 끝나면 저장을 지우고 플레이 기록을 한 줄 남긴다.
    ///
    /// 칸이 바뀔 때마다 씬을 다시 불러온다. 전투마다 화면 오브젝트를 새로 만들기 때문에
    /// 이전 전투의 유닛·이벤트 구독이 남는 문제가 생기지 않는다. 판 정보는 RunSession(static)에 남는다.
    /// </summary>
    public class BattleBootstrap : MonoBehaviour
    {
        [SerializeField] private GridView gridView;
        [SerializeField] private UnitsView unitsView;
        [SerializeField] private BattleController battleController;
        [SerializeField] private RunDefinition runDefinition;

        private RunState run;
        private BattleState battle;
        private BattleHud hud;

        private void Start()
        {
            hud = BattleHud.Create();
            hud.EndTurnClicked += battleController.EndTurn;
            hud.UndoClicked += battleController.UndoLastMove;
            hud.NewRunConfirmed += AbandonAndRestart;
            hud.SetBattleButtonsVisible(false);

            if (runDefinition == null)
            {
                Debug.LogError("[BattleBootstrap] Run Definition이 비어 있습니다.", this);
                return;
            }

            try
            {
                run = RunSession.Current ??= LoadOrCreateRun();
            }
            catch (Exception e)
            {
                Debug.LogError($"[BattleBootstrap] 판 데이터 오류: {e.Message}", this);
                return;
            }

            if (run.Outcome != RunOutcome.Ongoing)
            {
                ShowRunOver();
                return;
            }

            SaveRun();

            // 보상을 고르지 않은 채 씬이 다시 열린 경우 (정상 흐름에서는 없지만 안전하게)
            if (run.CurrentOffer != null)
            {
                ShowRewards();
                return;
            }

            switch (run.CurrentNode.Type)
            {
                case RunNodeType.Battle:
                    StartBattle();
                    break;
                case RunNodeType.Rest:
                    ShowRest();
                    break;
            }
        }

        private void Update()
        {
            if (hud == null || run == null) return;

            hud.SetStatus(BuildStatus());
            AnnouncePhaseChange();
            battleController.InputBlocked = hud.IsConfirmOpen;
            hud.SetButtonStates(battleController.CanEndTurn, battleController.CanUndo);
            hud.SetUndoNote(battleController.UndoNote);
        }

        private void OnDestroy()
        {
            if (battle != null)
                battle.BattleEnded -= OnBattleEnded;
        }

        // ---------- 전투 ----------

        private void StartBattle()
        {
            try
            {
                battle = run.StartBattle();
            }
            catch (Exception e)
            {
                Debug.LogError($"[BattleBootstrap] 전투 데이터 오류: {e.Message}", this);
                return;
            }

            var turns = new TurnManager(battle);

            gridView.Build(battle.Grid);
            unitsView.Bind(battle);
            battleController.Initialize(battle, turns);
            battle.BattleEnded += OnBattleEnded;

            hud.SetBattleButtonsVisible(true);
            hud.SetHint("아군 클릭: 선택 · 파란 칸: 이동 · 빨간/보라 칸: 바로 공격 (마우스를 올리면 결과 미리보기) · 주황 칸: 적의 다음 공격\n" +
                        "회색 상자: 건물 (숫자 = 남은 층, 맞을 때마다 방어선 -1, 0이면 패배) · 자주 칸: 이번 턴 끝에 적 증원 (서 있으면 막고 피해) · 초록 칸: 중요 인물 목표\n" +
                        "주황 원통: 폭발 통 (맞거나 부딪히면 터져서 주변 4칸 피해) · 갈색 칸: 이번 적 턴에 낙석 (편 가리지 않고 피해, 적을 밀어 넣을 수 있음)\n" +
                        "건물을 지키려면: 주황 줄 위에 아군을 세워 대신 맞거나, 공격하려는 적을 밀어 방향을 틀거나, 먼저 처치\n" +
                        "A: 보기 전환 (함께 / 이동만 / 공격만) · 우클릭: 선택 해제 · 아군을 일부러 공격할 때는 A로 '공격만'");

            // 적이 먼저 첫 공격을 예고한 상태로 플레이어 턴 시작
            EnemyTurn.PlanOpening(battle);
            turns.StartBattle();
        }

        private void OnBattleEnded(BattleOutcome outcome)
        {
            StartCoroutine(FinishBattleAfterAnimations());
        }

        private IEnumerator FinishBattleAfterAnimations()
        {
            // 마지막 공격 연출을 다 보여준 뒤에 결과 창을 띄운다
            while (unitsView.IsAnimating)
                yield return null;
            yield return new WaitForSeconds(0.4f);

            run.FinishBattle(battle, battleController.TurnNumber);
            hud.SetBattleButtonsVisible(false);
            hud.SetHint("");

            if (run.Outcome != RunOutcome.Ongoing)
                EndRun();
            else if (run.CurrentOffer != null)
                ShowRewards();
            else
                ShowNextPanel("전투 승리");

            // 보상 창에서 꺼도 전투를 다시 하지 않도록, 결과가 반영된 지금 저장한다
            if (run.Outcome == RunOutcome.Ongoing)
                SaveRun();
        }

        // ---------- 보상 카드 ----------

        private void ShowRewards()
        {
            var cards = run.CurrentOffer.Select(card => new BattleHud.CardInfo
            {
                Name = card.Name,
                Rarity = RarityName(card.Rarity),
                RarityColor = RarityColor(card.Rarity),
                Benefits = string.Join("\n", card.Benefits.Select(e => "· " + e.Describe())),
                Costs = string.Join("\n", card.Costs.Select(e => "· " + e.Describe()))
            }).ToList();

            hud.ShowCardChoice($"전투 승리! 보상을 하나 고르세요\n<size=26>{PartySummary()}</size>", cards, index =>
            {
                string chosen = run.CurrentOffer[index].Name;
                run.ChooseCard(index);
                SaveRun();
                ShowNextPanel($"'{chosen}' 획득");
            });
        }

        private void ShowNextPanel(string title)
        {
            hud.ShowPanel(title, $"{PartySummary()}\n{EffectsSummary()}\n\n다음: {NextNodeName()}", "다음으로", ReloadScene);
        }

        private static string RarityName(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Rare: return "희귀";
                case CardRarity.Legendary: return "전설";
                default: return "일반";
            }
        }

        private static Color RarityColor(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Rare: return new Color(0.45f, 0.7f, 1f);
                case CardRarity.Legendary: return new Color(1f, 0.8f, 0.3f);
                default: return new Color(0.8f, 0.8f, 0.8f);
            }
        }

        // ---------- 회복소 ----------

        private void ShowRest()
        {
            hud.ShowPanel(
                "회복소",
                $"아군 전원의 체력을 {run.RestHealAmount} 회복합니다.\n쓰러진 아군도 일어납니다.\n\n{PartySummary()}",
                "휴식하기",
                () =>
                {
                    run.Rest();
                    if (run.Outcome != RunOutcome.Ongoing)
                    {
                        EndRun();
                        return;
                    }
                    SaveRun();
                    ShowNextPanel("휴식 완료");
                });
        }

        // ---------- 판 종료 ----------

        private TurnPhase lastAnnouncedPhase = TurnPhase.NotStarted;

        /// <summary>턴이 바뀌면 화면 가운데에 크게 알린다 (7-1 손맛 연출).</summary>
        private void AnnouncePhaseChange()
        {
            TurnPhase phase = battle != null && battle.Outcome == BattleOutcome.Ongoing ? battleController.Phase : TurnPhase.NotStarted;
            if (phase == lastAnnouncedPhase)
                return;
            lastAnnouncedPhase = phase;

            if (phase == TurnPhase.Player)
                hud.ShowBanner($"{battleController.TurnNumber}턴 · 내 차례", new Color(0.55f, 0.8f, 1f));
            else if (phase == TurnPhase.Enemy)
                hud.ShowBanner("적 차례", new Color(1f, 0.5f, 0.4f));
        }

        /// <summary>판이 방금 끝났을 때 한 번만 호출: 저장을 지우고 플레이 기록을 남긴다.</summary>
        private void EndRun()
        {
            SaveSystem.Delete();
            SaveSystem.AppendLog(run.ToLogEntry(runDefinition.RunId, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            ShowRunOver();
        }

        /// <summary>'새로 시작' 확인: 지금 판을 포기 기록으로 남기고 처음부터.</summary>
        private void AbandonAndRestart()
        {
            if (run != null && run.Outcome == RunOutcome.Ongoing)
            {
                RunLogEntry entry = run.ToLogEntry(runDefinition.RunId, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                entry.result = "Abandoned";
                SaveSystem.AppendLog(entry);
            }

            SaveSystem.Delete();
            RunSession.Current = null;
            ReloadScene();
        }

        private void ShowRunOver()
        {
            hud.SetBattleButtonsVisible(false);
            hud.SetNewRunButtonVisible(false);

            bool won = run.Outcome == RunOutcome.Won;
            hud.ShowPanel(
                won ? "모든 전투 승리!" : "패배",
                won ? $"끝까지 살아남았습니다.\n\n{PartySummary()}" : LossReason(),
                "새로 시작",
                () =>
                {
                    RunSession.Current = null;
                    ReloadScene();
                });
        }

        // ---------- 저장 ----------

        /// <summary>저장 파일이 있으면 이어서, 없거나 맞지 않으면 새 판.</summary>
        private RunState LoadOrCreateRun()
        {
            if (SaveSystem.TryLoad(out RunSaveData save))
            {
                try
                {
                    RunState restored = runDefinition.Restore(save);
                    Debug.Log($"[BattleBootstrap] 저장된 판을 이어서 합니다 (칸 {restored.NodeIndex + 1}/{restored.Nodes.Count}).");
                    return restored;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[BattleBootstrap] 저장을 불러올 수 없어 새 판으로 시작합니다: {e.Message}");
                    SaveSystem.Delete();
                }
            }
            return runDefinition.CreateRun();
        }

        private void SaveRun()
        {
            if (run.Outcome != RunOutcome.Ongoing || run.InBattle)
                return;
            SaveSystem.Save(run.ToSaveData(runDefinition.RunId));
        }

        private void ReloadScene()
        {
            SceneManager.LoadScene(gameObject.scene.name);
        }

        // ---------- 표시 문자열 ----------

        private string BuildStatus()
        {
            var sb = new StringBuilder();
            bool inBattle = battle != null && battle.Outcome == BattleOutcome.Ongoing;

            if (run.Outcome != RunOutcome.Ongoing)
                sb.Append("판 종료");
            else if (run.CurrentNode.Type == RunNodeType.Rest)
                sb.Append($"회복소  ·  칸 {run.NodeIndex + 1}/{run.Nodes.Count}");
            else
            {
                sb.Append($"전투 {run.CurrentBattleNumber}/{run.TotalBattles}");
                if (inBattle && battleController.TurnNumber > 0)
                    sb.Append($"  ·  턴 {battleController.TurnNumber} {(battleController.Phase == TurnPhase.Enemy ? "(적 차례)" : "(내 차례)")}");
            }

            // 전투 중에는 유닛 머리 위 숫자가 실제 체력이다. 파티 체력은 전투가 끝나야 갱신된다.
            if (inBattle)
            {
                sb.Append('\n').Append(ObjectiveLine());
                string modeLabel = battleController.ModeLabel;
                if (modeLabel.Length > 0)
                    sb.Append('\n').Append(modeLabel);
            }
            else
            {
                sb.Append('\n').Append(PartySummary());
            }

            string effects = EffectsSummary();
            if (effects.Length > 0)
                sb.Append('\n').Append("<size=22>").Append(effects).Append("</size>");

            return sb.ToString();
        }

        private string PartySummary()
        {
            return string.Join("   ", run.Party.Select(m => m.ToString())) + $"   방어선 {run.Defense}/{RunRules.MaxDefense}";
        }

        private string LossReason()
        {
            string where = $"전투 {run.CurrentBattleNumber}/{run.TotalBattles}";
            if (run.Defense <= 0)
                return $"{where}에서 방어선이 무너졌습니다.";
            if (battle != null && battle.Units.Any(u => u.Data.IsVip && !u.IsAlive))
                return $"{where}에서 중요 인물을 지키지 못했습니다.";
            return $"{where}에서 쓰러졌습니다.";
        }

        /// <summary>전투 중 왼쪽 위: 목표와 방어선.</summary>
        private string ObjectiveLine()
        {
            BattleObjective objective = battle.Objective;
            string goal = objective.Type == ObjectiveType.Survive
                ? $"목표: {objective.SurviveTurns}턴 버티기 (지금 {Math.Max(1, battle.Turn)}턴째)"
                : $"목표: {objective.Describe()}";
            string defense = battle.Defense.HasValue ? $"   ·   방어선 {battle.Defense.Value}/{RunRules.MaxDefense}" : "";
            return goal + defense;
        }

        /// <summary>지금까지 고른 카드와 다음 전투에 추가될 적.</summary>
        private string EffectsSummary()
        {
            var parts = new System.Collections.Generic.List<string>();
            if (run.ChosenCards.Count > 0)
                parts.Add("카드: " + string.Join(", ", run.ChosenCards.Select(c => c.Name)));
            if (run.PendingExtraEnemies.Count > 0)
                parts.Add("다음 전투 추가 적: " + string.Join(", ", run.PendingExtraEnemies.Select(e => e.Name)));
            return string.Join("  ·  ", parts);
        }

        private string NextNodeName()
        {
            RunNode next = run.CurrentNode;
            if (next == null) return "없음";
            return next.Type == RunNodeType.Rest ? "회복소" : $"전투 {run.CurrentBattleNumber}/{run.TotalBattles}";
        }
    }
}
