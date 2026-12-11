using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Combat
{
    /// <summary>
    /// 스킬로 지정할 수 있는 칸과 실제로 맞는 칸 계산. 모든 스킬은 상하좌우 직선 방향으로만 쓴다.
    /// 플레이어 조작(GetTargets)과 적 예고·AI(FindImpact, GetDangerTiles)가 같은 규칙을 공유한다.
    /// </summary>
    public static class SkillTargeting
    {
        /// <summary>플레이어가 지금 클릭할 수 있는 칸. 매번 새 집합을 반환한다.</summary>
        public static HashSet<GridPos> GetTargets(BattleState state, Unit user, SkillData skill)
        {
            var targets = new HashSet<GridPos>();
            if (skill == null)
                return targets;

            foreach (GridPos dir in GridPos.Directions4)
            {
                if (skill.Shape == SkillShape.Artillery)
                {
                    for (int distance = skill.MinRange; distance <= skill.MaxRange; distance++)
                    {
                        GridPos pos = user.Pos + dir * distance;
                        if (!state.Grid.InBounds(pos)) break;
                        targets.Add(pos);
                    }
                }
                else if (skill.Shape == SkillShape.Sweep || skill.Shape == SkillShape.Beam)
                {
                    // 넓은 공격은 범위 안에 누군가 있는 방향만 고를 수 있다. 클릭하는 칸은 바로 앞 칸
                    GridPos? impact = FindImpact(state, skill, user.Pos, dir, 0, user);
                    if (impact.HasValue && GetAffectedTiles(state, skill, user.Pos, dir, 0).Exists(p => UnitAt(state, p, user) != null))
                        targets.Add(impact.Value);
                }
                else
                {
                    // 근접·투사체는 실제로 유닛이 맞는 방향만 고를 수 있다
                    GridPos? impact = FindImpact(state, skill, user.Pos, dir, 0, user);
                    if (impact.HasValue && state.GetUnitAt(impact.Value) != null)
                        targets.Add(impact.Value);
                }
            }

            return targets;
        }

        /// <summary>
        /// from에서 dir 방향으로 스킬을 쓰면 효과가 일어나는 칸. 없으면 null.
        ///   근접: 바로 옆 칸 (비어 있어도 반환)
        ///   투사체: 처음 만나는 유닛의 칸. 벽에 막히거나 최소 사거리보다 가까운 유닛에 막히면 null
        ///   곡사: from + dir * distance
        ///   휩쓸기·광선: 바로 앞 칸 (광선은 바로 앞이 벽이면 null)
        /// ignore로 지정한 유닛은 없는 것으로 친다 (AI가 "여기로 이동하면?"을 계산할 때 원래 자리를 비우는 용도).
        /// </summary>
        public static GridPos? FindImpact(BattleState state, SkillData skill, GridPos from, GridPos dir, int distance, Unit ignore)
        {
            switch (skill.Shape)
            {
                case SkillShape.Melee:
                {
                    GridPos pos = from + dir;
                    return state.Grid.InBounds(pos) ? pos : (GridPos?)null;
                }

                case SkillShape.Projectile:
                {
                    for (int d = 1; d <= skill.MaxRange; d++)
                    {
                        GridPos pos = from + dir * d;
                        if (!state.Grid.InBounds(pos) || state.Grid.GetTile(pos).Type == TileType.Wall)
                            return null;

                        if (UnitAt(state, pos, ignore) != null)
                            return d >= skill.MinRange ? pos : (GridPos?)null;
                    }
                    return null;
                }

                case SkillShape.Artillery:
                {
                    GridPos pos = from + dir * distance;
                    return state.Grid.InBounds(pos) ? pos : (GridPos?)null;
                }

                case SkillShape.Sweep:
                {
                    GridPos pos = from + dir;
                    return state.Grid.InBounds(pos) ? pos : (GridPos?)null;
                }

                case SkillShape.Beam:
                {
                    GridPos pos = from + dir;
                    return state.Grid.InBounds(pos) && state.Grid.GetTile(pos).Type != TileType.Wall ? pos : (GridPos?)null;
                }
            }

            return null;
        }

        /// <summary>
        /// 피해를 입는 칸 전체 (유닛 유무와 상관없이). 근접·투사체·곡사는 효과 칸 하나,
        /// 휩쓸기는 앞 칸과 양옆, 광선은 벽이나 맵 끝 전까지 최대 사거리의 줄 전체.
        /// </summary>
        public static List<GridPos> GetAffectedTiles(BattleState state, SkillData skill, GridPos from, GridPos dir, int distance)
        {
            var tiles = new List<GridPos>();
            switch (skill.Shape)
            {
                case SkillShape.Sweep:
                {
                    GridPos front = from + dir;
                    var side = new GridPos(dir.Y, dir.X); // 공격 방향에 수직
                    foreach (GridPos pos in new[] { front - side, front, front + side })
                        if (state.Grid.InBounds(pos))
                            tiles.Add(pos);
                    break;
                }

                case SkillShape.Beam:
                {
                    for (int d = 1; d <= skill.MaxRange; d++)
                    {
                        GridPos pos = from + dir * d;
                        if (!state.Grid.InBounds(pos) || state.Grid.GetTile(pos).Type == TileType.Wall)
                            break;
                        tiles.Add(pos);
                    }
                    break;
                }

                default:
                {
                    GridPos? impact = FindImpact(state, skill, from, dir, distance, null);
                    if (impact.HasValue)
                        tiles.Add(impact.Value);
                    break;
                }
            }
            return tiles;
        }

        /// <summary>적 예고를 화면에 표시할 칸. 투사체는 날아가는 길 전체를 표시한다.</summary>
        public static List<GridPos> GetDangerTiles(BattleState state, SkillData skill, GridPos from, GridPos dir, int distance)
        {
            var tiles = new List<GridPos>();

            if (skill.Shape == SkillShape.Projectile)
            {
                for (int d = 1; d <= skill.MaxRange; d++)
                {
                    GridPos pos = from + dir * d;
                    if (!state.Grid.InBounds(pos) || state.Grid.GetTile(pos).Type == TileType.Wall)
                        break;

                    tiles.Add(pos);
                    if (state.GetUnitAt(pos) != null)
                        break;
                }
                return tiles;
            }

            return GetAffectedTiles(state, skill, from, dir, distance);
        }

        internal static Unit UnitAt(BattleState state, GridPos pos, Unit ignore)
        {
            Unit unit = state.GetUnitAt(pos);
            return unit == ignore ? null : unit;
        }
    }
}
