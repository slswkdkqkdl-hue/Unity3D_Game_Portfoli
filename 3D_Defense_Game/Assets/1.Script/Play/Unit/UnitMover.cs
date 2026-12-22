using UnityEngine;

public class UnitMover : MonoBehaviour
{
    [SerializeField] private float searchInterval = 0.3f;

    private UnitBase owner;
    private UnitStats stats;
    private float searchTimer;

    // 이동 컴포넌트가 참조할 유닛 코어와 스탯을 초기화하고 탐색 타이머에 오차를 두기
    public void Init(UnitBase unit, UnitStats unitStats)
    {
        owner = unit;
        stats = unitStats;
        searchTimer = Random.Range(0f, searchInterval);
    }

    // 대상이 활성 상태이고 생존해 있으며 피격 가능한지 검사
    public bool IsValidTarget(Transform target)
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return false;

        UnitBase unit = target.GetComponentInParent<UnitBase>();
        if (unit != null && unit.IsDead)
            return false;

        return target.GetComponent<IDamageable>() != null ||
               target.GetComponentInParent<IDamageable>() != null;
    }

    // 탐지 범위 내 가장 가까운 유효한 적을 찾아 현재 타겟으로 지정
    public bool TryAcquireNearbyEnemy()
    {
        if (BattlefieldManager.I == null) return false;

        Transform closest = BattlefieldManager.I.GetClosestUnitInRange(
            owner.team, transform.position, stats.DetectRange);

        if (!IsValidTarget(closest)) return false;

        owner.TargetTransform = closest;
        return true;
    }

    // 기본 목표(성 등)로 전진하며 주기적으로 적을 탐색해 교전 추적으로 전환
    public void TickMoveToObjective()
    {
        if (SearchTick() && owner.TargetTransform != owner.ObjectiveTransform)
        {
            owner.ChangeState(UnitBase.UnitState.ChaseTarget);
            return;
        }

        if (!IsValidTarget(owner.ObjectiveTransform))
        {
            owner.RefreshObjective();
        }

        if (!IsValidTarget(owner.ObjectiveTransform))
        {
            owner.TargetTransform = null;
            owner.ChangeState(UnitBase.UnitState.Idle);
            return;
        }

        owner.TargetTransform = owner.ObjectiveTransform;
        MoveOrAttack(owner.TargetTransform);
    }

    // 선택된 적 유닛을 추적하며 대상이 무효해지거나 너무 멀어지면 주변 적 탐색 후 성으로 복귀
    public void TickChaseTarget()
    {
        Transform target = owner.TargetTransform;

        if (!IsValidTarget(target) || target == owner.ObjectiveTransform)
        {
            FallbackToEnemyOrObjective();
            return;
        }

        Vector3 offset = target.position - transform.position;
        offset.y = 0f;

        float maxChaseRange = Mathf.Max(stats.AttackRange, stats.DetectRange);
        if (offset.sqrMagnitude > maxChaseRange * maxChaseRange)
        {
            FallbackToEnemyOrObjective();
            return;
        }

        MoveOrAttack(target);
    }

    // 현재 타겟을 잃거나 벗어나면 1) 주변 적 재탐색, 2) 없으면 성 공격 포인트 갱신 후 복귀
    private void FallbackToEnemyOrObjective()
    {
        searchTimer = 0f;

        // 주변에 적이 있으면
        if (TryAcquireNearbyEnemy() && owner.TargetTransform != owner.ObjectiveTransform)
        {
            owner.ChangeState(UnitBase.UnitState.ChaseTarget);
            return;
        }

        owner.RefreshObjective();
        owner.TargetTransform = owner.ObjectiveTransform;

        if (IsValidTarget(owner.ObjectiveTransform))
            owner.ChangeState(UnitBase.UnitState.MoveToObjective);
        else
            owner.ChangeState(UnitBase.UnitState.Idle);
    }

    // 탐색 주기가 지났는지 확인하고 타이머를 초기화한 뒤 적 탐색을 실행
    private bool SearchTick()
    {
        searchTimer += Time.deltaTime;
        if (searchTimer < searchInterval) return false;
        searchTimer = 0f;
        return TryAcquireNearbyEnemy();
    }

    // 공격 범위 진입 시 공격 상태로 전환하고, 아니면 분리 벡터를 반영해 회전·이동
    private void MoveOrAttack(Transform target)
    {
        Vector3 offset = target.position - transform.position;
        offset.y = 0f;

        float range = stats.AttackRange;
        if (offset.sqrMagnitude <= range * range)
        {
            owner.ChangeState(UnitBase.UnitState.Attack);
            return;
        }

        Vector3 separation = BattlefieldManager.I != null
            ? BattlefieldManager.I.GetSeparationVector(gameObject, transform.position)
            : Vector3.zero;
        separation.y = 0f;

        Vector3 dir = (offset.normalized + separation).normalized;
        if (dir == Vector3.zero) return;

        Quaternion rot = Quaternion.LookRotation(dir);
        float moveRotateSpeed = stats != null ? stats.MoveRotateSpeed : 15f;
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, moveRotateSpeed * Time.deltaTime);
        transform.position += dir * stats.MoveSpeed * Time.deltaTime;
    }
}