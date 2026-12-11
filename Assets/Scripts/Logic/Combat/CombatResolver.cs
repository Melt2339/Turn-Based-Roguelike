using System;
using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Combat
{
    /// <summary>
    /// 스킬 효과를 계산해서 BattleState에 반영하고, 일어난 일을 순서대로 기록한다.
    /// 밀어내기 규칙:
    ///   빈 바닥 → 이동 / 벽·맵 끝 → 제자리, 충돌 피해 / 다른 유닛 → 둘 다 제자리, 둘 다 충돌 피해 / 낭떠러지 → 즉사
    /// 피해로 죽은 유닛은 밀려나지 않는다. 건물은 밀리지 않는다 (부딪혀 오는 유닛과는 둘 다 충돌 피해).
    /// 건물 피해 규칙(한 번에 1, 방어선 감소)은 BattleState.ApplyDamage가 처리한다.
    /// </summary>
    internal static class CombatResolver
    {
        /// <summary>벽·맵 끝·유닛에 부딪혔을 때 피해. (6-4 수치 개편: 체력 스케일 약 4배에 맞춰 1 → 2)</summary>
        public const int CollisionDamage = 2;

        public static List<CombatEvent> Resolve(BattleState state, Unit attacker, SkillData skill, GridPos target)
        {
            var log = new List<CombatEvent>();

            switch (skill.Shape)
            {
                case SkillShape.Melee:
                case SkillShape.Projectile:
                {
                    Unit victim = state.GetUnitAt(target);
                    if (victim != null)
                    {
                        state.ApplyDamage(victim, skill.Damage, log);
                        if (victim.IsAlive)
                            Push(state, victim, DirectionOf(attacker.Pos, target), log);
                    }
                    break;
                }

                case SkillShape.Artillery:
                {
                    Unit center = state.GetUnitAt(target);
                    if (center != null)
                        state.ApplyDamage(center, skill.Damage, log);

                    // 먼저 대상을 모아둔 뒤 민다 (미는 도중 위치가 바뀌어도 대상이 흔들리지 않게)
                    var pushes = new List<(Unit unit, GridPos dir)>();
                    foreach (GridPos dir in GridPos.Directions4)
                    {
                        Unit neighbor = state.GetUnitAt(target + dir);
                        if (neighbor != null)
                            pushes.Add((neighbor, dir));
                    }

                    foreach ((Unit unit, GridPos dir) in pushes)
                        if (unit.IsAlive)
                            Push(state, unit, dir, log);
                    break;
                }

                case SkillShape.Sweep:
                case SkillShape.Beam:
                {
                    // 범위 안 유닛을 먼저 모두 모은 뒤 피해 → (휩쓸기만) 밀기. 처리 중 위치가 바뀌어도 대상이 흔들리지 않게
                    GridPos dir = DirectionOf(attacker.Pos, target);
                    var victims = new List<Unit>();
                    foreach (GridPos pos in SkillTargeting.GetAffectedTiles(state, skill, attacker.Pos, dir, 0))
                    {
                        Unit unit = state.GetUnitAt(pos);
                        if (unit != null && unit != attacker)
                            victims.Add(unit);
                    }

                    foreach (Unit victim in victims)
                        state.ApplyDamage(victim, skill.Damage, log);

                    if (skill.Shape == SkillShape.Sweep)
                        foreach (Unit victim in victims)
                            if (victim.IsAlive)
                                Push(state, victim, dir, log);
                    break;
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(skill), skill.Shape, "처리하지 않은 스킬 형태");
            }

            return log;
        }

        public static void Push(BattleState state, Unit unit, GridPos dir, List<CombatEvent> log)
        {
            if (unit.Data.IsBuilding)
                return;

            GridPos from = unit.Pos;
            GridPos to = from + dir;

            if (!state.Grid.InBounds(to) || state.Grid.GetTile(to).Type == TileType.Wall)
            {
                log.Add(CombatEvent.Bumped(unit, from, to));
                state.ApplyDamage(unit, CollisionDamage, log);
                return;
            }

            Unit blocker = state.GetUnitAt(to);
            if (blocker != null)
            {
                log.Add(CombatEvent.Bumped(unit, from, to));
                state.ApplyDamage(unit, CollisionDamage, log);
                state.ApplyDamage(blocker, CollisionDamage, log);
                return;
            }

            if (state.Grid.GetTile(to).Type == TileType.Chasm)
            {
                state.Fall(unit, to, log);
                return;
            }

            state.Relocate(unit, to);
            log.Add(CombatEvent.Pushed(unit, from, to));
        }

        private static GridPos DirectionOf(GridPos from, GridPos to)
        {
            return new GridPos(Math.Sign(to.X - from.X), Math.Sign(to.Y - from.Y));
        }
    }
}
