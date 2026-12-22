using UnityEngine;

public class UnitStats : MonoBehaviour
{
    public int CurrentHp { get; private set; }
    public int CurrentMp { get; private set; }
    public int Attack { get; private set; }
    public int Defense { get; private set; }
    public float AttackSpeed { get; private set; }
    public float MoveSpeed { get; private set; }
    public float DetectRange { get; private set; }
    public float AttackRange { get; private set; }
    public float AtkRotateSpeed { get; private set; }
    public float MoveRotateSpeed { get; private set; }
    public int Exp { get; private set; }

    public bool IsDead { get; private set; }

    public void Init(UnitData data)
    {
        IsDead = false;
        if (data == null) return;

        CurrentHp = data.hp;
        CurrentMp = data.mp;
        Attack = data.attack;
        Defense = data.defense;
        AttackSpeed = data.attackSpeed;
        MoveSpeed = data.moveSpeed;
        DetectRange = data.detectRange;
        AttackRange = data.attackRange;
        Exp = data.Exp;
        AtkRotateSpeed = data.atk_rotateSpeed > 0f ? data.atk_rotateSpeed : 15f;
        MoveRotateSpeed = data.move_rotateSpeed > 0f ? data.move_rotateSpeed : 15f;
    }

    /// <summary>사망에 이르렀으면 true 반환</summary>
    public bool ApplyDamage(int damage)
    {
        if (IsDead) return false;
        CurrentHp = Mathf.Max(0, CurrentHp - damage);
        return CurrentHp <= 0;
    }

    /// <summary>중복 Die 방지용 원자적 마킹</summary>
    public bool MarkDead()
    {
        if (IsDead) return false;
        IsDead = true;
        return true;
    }
}