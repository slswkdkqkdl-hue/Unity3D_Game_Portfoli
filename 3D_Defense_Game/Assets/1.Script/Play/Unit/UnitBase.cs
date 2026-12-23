using UnityEngine;

public class UnitBase : MonoBehaviour, IDamageable, ICombatEntity
{
    public enum UnitState
    {
        Idle, // 대기 상태
        MoveToObjective, // 적 성 이동
        ChaseTarget, // 시야에 들어온 적 쫒는상태
        Attack, // 공격
        Die // 죽었을떄
    }

    [Header("데이터 및 팀")]
    public UnitData MyUnitData { get; private set; }
    public Team team { get; private set; }

    [Header("외형·애니메이션")]
    [SerializeField] private SkinnedMeshRenderer bodyRenderer;
    [SerializeField] private Material playerMat;
    [SerializeField] private Material enemyMat;
    [SerializeField] private Animator animator;

    [Header("목표")]
    [SerializeField] protected Transform objectiveTransform;
    public Transform ObjectiveTransform => objectiveTransform;
    public Transform TargetTransform { get; set; }
    public UnitState CurrentState { get; private set; }
    public bool IsDead => stats != null && stats.IsDead;

    private UnitStats stats;
    private UnitMover mover;
    private UnitCombat combat;

    public UnitStats Stats => stats;

    protected virtual void Awake()
    {
        stats = GetComponent<UnitStats>();
        mover = GetComponent<UnitMover>();
        combat = GetComponent<UnitCombat>();
    }

    // 소환시 셋팅
    public virtual void Init(UnitData data, Team newTeam)
    {
        MyUnitData = data;
        team = newTeam;
        TargetTransform = null;
        objectiveTransform = null;

        stats.Init(data);
        ApplyTeamVisual(newTeam); // 팀색변경 
        RefreshObjective(); // 한번 적성 공격 포인트 찾기

        mover.Init(this, stats); 
        combat.Init(this, stats, animator);

        BattlefieldManager.I?.RegisterUnit(this, team); // 배틀필드 등록 

        ChangeState(UnitState.Idle); // 처음은 대기 
    }
    // 팀에 따라 머테리얼 변경
    private void ApplyTeamVisual(Team newTeam)
    {
        if (bodyRenderer == null) return;
        Material mat = newTeam == Team.Ally ? playerMat : enemyMat;
        if (mat != null) bodyRenderer.sharedMaterial = mat;
    }
    // 팀에 따라 공격 포인트 지정받기 
    public void RefreshObjective()
    {
        if (team == Team.Ally && EnemyCastle.I != null)
            objectiveTransform = EnemyCastle.I.GetClosestAttackPoint(transform.position);
        else if (team != Team.Ally && MainCastle.I != null)
            objectiveTransform = MainCastle.I.GetClosestAttackPoint(transform.position);
    }

    protected virtual void Update()
    {
        if (IsDead) return;

        combat.TickCooldown(Time.deltaTime); // 공격 쿨타임 은계쏙돔

        switch (CurrentState)
        {
            case UnitState.Idle:
                if (mover.TryAcquireNearbyEnemy())
                    ChangeState(UnitState.ChaseTarget);
                else if (mover.IsValidTarget(objectiveTransform))
                    ChangeState(UnitState.MoveToObjective);
                break;

            case UnitState.MoveToObjective: // 성으로 이동
                mover.TickMoveToObjective();
                break;

            case UnitState.ChaseTarget: // 적 추격
                mover.TickChaseTarget();
                break;

            case UnitState.Attack:
                combat.TickAttack();
                break;
        }
    }

    public void ChangeState(UnitState newState)
    {
        if (CurrentState == newState) return;
        CurrentState = newState;

        if (animator == null) return;

        switch (newState)
        {
            case UnitState.Idle:
            case UnitState.Attack:
            case UnitState.Die:
                animator.SetFloat("Speed", 0f);
                break;
            case UnitState.MoveToObjective:
            case UnitState.ChaseTarget:
                animator.SetFloat("Speed", 1f);
                break;
        }

    }

    public virtual void TakeDamage(int damage, ICombatEntity attacker)
    {
        if (IsDead) return;

        if (stats.ApplyDamage(damage))
            Die(attacker);
    }

    public virtual void Die(ICombatEntity attacker)
    {
        if (!stats.MarkDead()) return;
        ChangeState(UnitState.Die);

        if (attacker is HeroBase hero && hero.team == Team.Ally)
            hero.GainExp(stats.Exp);

        BattlefieldManager.I?.UnregisterUnit(this, team);

        if (MyUnitData != null && team == Team.Ally && ResourceManager.I != null)
            ResourceManager.I.DecreasePopulation(MyUnitData.population);

        if (UnitPoolManager.I != null)
            UnitPoolManager.I.ReturnToPool(this);
        else
            Destroy(gameObject);
    }

    public CombatEntityData GetEntityData()
    {
        return new CombatEntityData
        {
            entityName = MyUnitData != null ? MyUnitData.Unit_Name : "Unknown",
            currentHp = stats.CurrentHp,
            currentMp = stats.CurrentMp,
            currentAttack = stats.Attack,
            currentDefense = stats.Defense,
            currentAttackSpeed = stats.AttackSpeed,
            currentMoveSpeed = stats.MoveSpeed,
            detectRange = stats.DetectRange,
            attackRange = stats.AttackRange,
            image = MyUnitData != null ? MyUnitData.portrait : null
        };
    }
}