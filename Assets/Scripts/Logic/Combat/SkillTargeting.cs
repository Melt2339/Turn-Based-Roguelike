using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Combat
{
    /// <summary>스킬로 지정할 수 있는 칸 계산. 모든 스킬은 상하좌우 직선 방향으로만 쓴다. 매번 새 집합을 반환한다.</summary>
    public static class SkillTargeting
    {
        public static HashSet<GridPos> GetTargets(BattleState state, Unit user, SkillData skill)
        {
            var targets = new HashSet<GridPos>();
            if (skill == null)
                return targets;

            foreach (GridPos dir in GridPos.Directions4)
            {
                switch (skill.Shape)
                {
                    case SkillShape.Melee:
                        AddMelee(state, user, dir, targets);
                        break;
                    case SkillShape.Projectile:
                        AddProjectile(state, user, skill, dir, targets);
                        break;
                    case SkillShape.Artillery:
                        AddArtillery(state, user, skill, dir, targets);
                        break;
                }
            }

            return targets;
        }

        // 바로 옆 칸에 유닛(적·아군 모두)이 있으면 대상
        private static void AddMelee(BattleState state, Unit user, GridPos dir, HashSet<GridPos> targets)
        {
            GridPos pos = user.Pos + dir;
            if (state.GetUnitAt(pos) != null)
                targets.Add(pos);
        }

        // 직선으로 나아가며 처음 만나는 유닛이 대상. 벽이나 맵 끝에서 멈춘다.
        // 처음 만나는 유닛이 최소 사거리보다 가까우면 그 방향으로는 쏠 수 없다.
        private static void AddProjectile(BattleState state, Unit user, SkillData skill, GridPos dir, HashSet<GridPos> targets)
        {
            for (int distance = 1; distance <= skill.MaxRange; distance++)
            {
                GridPos pos = user.Pos + dir * distance;
                if (!state.Grid.InBounds(pos) || state.Grid.GetTile(pos).Type == TileType.Wall)
                    return;

                if (state.GetUnitAt(pos) != null)
                {
                    if (distance >= skill.MinRange)
                        targets.Add(pos);
                    return;
                }
            }
        }

        // 장애물을 넘어가므로 사거리 안의 직선상 칸은 모두 대상 (빈 칸도 가능: 주변 밀어내기용)
        private static void AddArtillery(BattleState state, Unit user, SkillData skill, GridPos dir, HashSet<GridPos> targets)
        {
            for (int distance = skill.MinRange; distance <= skill.MaxRange; distance++)
            {
                GridPos pos = user.Pos + dir * distance;
                if (!state.Grid.InBounds(pos))
                    return;
                targets.Add(pos);
            }
        }
    }
}
