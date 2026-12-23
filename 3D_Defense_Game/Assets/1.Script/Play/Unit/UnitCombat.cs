using UnityEngine;

public class UnitCombat : MonoBehaviour
{
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");

    private UnitBase owner;
    private UnitStats stats;
    private Animator animator;
    private float attackCooldown; // 0 이하면 공격 가능 상태

    // 공격 모션 중인지 확인하는 플래그
    public bool IsAttacking { get; private set; }

    // 전투 컴포넌트 참조와 초기 공격 쿨타임을 설정
    public void Init(UnitBase unit, UnitStats unitStats, Animator anim)
    {
        owner = unit;
        stats = unitStats;
        animator = anim;
        attackCooldown = 0f;
        IsAttacking = false; // 풀링 재사용 시 굳음 방지
        SyncAttackSpeedParameter();
    }

    // 공격 모션 시작 
    public void OnAttackStart()
    {
        IsAttacking = true;
    }

    //  공격 모션 끝 
    public void OnAttackEnd()
    {
        IsAttacking = false;
    }

    // 사망/풀 복귀 시 강제 해제용
    public void ResetAttackState()
    {
        IsAttacking = false;
    }

    // 애니메이션 이벤트 메서드 (실제 공격 타이밍)
    public void OnAttackHit()
    {
        if (owner == null || stats == null || owner.IsDead)
            return;

        UnitMover mover = owner.GetComponent<UnitMover>();
        Transform target = owner.TargetTransform;

        // 타격 순간에 대상이 죽었거나 무효해졌으면 데미지 스킵
        if (mover == null || !mover.IsValidTarget(target))
            return;

        // 근접/일반 타겟 기준 사거리 재검증 (성 목표는 예외)
        Vector3 offset = target.position - transform.position;
        offset.y = 0f;
        float range = stats.AttackRange;
        if (target != owner.ObjectiveTransform && offset.sqrMagnitude > range * range)
            return;

        IDamageable damageable = target.GetComponent<IDamageable>()
            ?? target.GetComponentInParent<IDamageable>();

        damageable?.TakeDamage(stats.Attack, owner);
    }

    // 상태와 무관하게 매 프레임 호출해 쿨타임 줄이기
    public void TickCooldown(float deltaTime)
    {
        if (attackCooldown > 0f)
            attackCooldown -= deltaTime;
    }

    // 공격 속도(초당 횟수)를 공격 간격(초)으로 변환해 반환
    private float GetAttackInterval()
    {
        return stats.AttackSpeed > 0f ? 1f / stats.AttackSpeed : 0.2f;
    }

    // 현재 공격 속도를 애니메이터 AttackSpeed 파라미터에 반영
    private void SyncAttackSpeedParameter()
    {
        if (animator == null || stats == null) return;

        float speed = stats.AttackSpeed > 0f ? stats.AttackSpeed : 1f;
        animator.SetFloat(AttackSpeedHash, speed);
    }

    // 공격 상태에서 타겟 검증, 회전, 쿨타임 확인 및 트리거 발사를 수행
    public void TickAttack()
    {
        if (IsAttacking)
            return;

        UnitMover mover = owner.GetComponent<UnitMover>();
        Transform target = owner.TargetTransform;

        if (mover == null || !mover.IsValidTarget(target))
        {
            ReturnToObjective(mover);
            return;
        }

        Vector3 offset = target.position - transform.position;
        offset.y = 0f;

        float range = stats.AttackRange;
        if (target != owner.ObjectiveTransform && offset.sqrMagnitude > range * range)
        {
            ReturnToObjective(mover);
            return;
        }

        // 회전
        if (offset.sqrMagnitude > 0.001f)
        {
            Quaternion rot = Quaternion.LookRotation(offset.normalized);
            float atkRotateSpeed = stats != null ? stats.AtkRotateSpeed : 15f;
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, atkRotateSpeed * Time.deltaTime);
        }

        // 쿨타임이 아직 남았으면 대기
        if (attackCooldown > 0f)
            return;

        // --- 공격 실행 ---
        SyncAttackSpeedParameter();
        attackCooldown = GetAttackInterval();
        animator?.SetTrigger(AttackHash);
    }

    // 타겟을 잃거나 벗어나면 성 목표 이동 또는 대기 상태로 복귀
    private void ReturnToObjective(UnitMover mover)
    {
        owner.TargetTransform = owner.ObjectiveTransform;
        if (mover != null && mover.IsValidTarget(owner.ObjectiveTransform))
        {
            // 기본 목표(적 성)가 살아있으면 다시 성으로 이동
            owner.ChangeState(UnitBase.UnitState.MoveToObjective);
        }
        else
        {
            // 성도 없거나 무효하면 대기 상태로 전환
            owner.ChangeState(UnitBase.UnitState.Idle);
        }
    }
}