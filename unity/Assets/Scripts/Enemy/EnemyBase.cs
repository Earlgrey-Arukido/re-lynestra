using System;
using UnityEngine;
using ReLynestra.Core;
using ReLynestra.Player;

namespace ReLynestra.Enemy
{
    public enum EnemyState
    {
        Idle,
        Chase,
        Windup,   // 予備動作
        Attack,
        Stunned,
        Dead,
    }

    /// <summary>
    /// 敵AI状態機械。予備動作→攻撃、パリィでスタン。
    /// Easy/Normalではclash/parry/ultimateを使わない（本家仕様）。
    /// </summary>
    public abstract class EnemyBase : MonoBehaviour
    {
        public string DisplayName { get; protected set; } = "Enemy";
        public float MaxHp { get; protected set; } = 100f;
        public float Hp { get; private set; }
        public bool IsElite { get; protected set; }
        public EnemyState State { get; private set; } = EnemyState.Idle;

        protected float MoveSpeed = 1.5f;
        protected float AttackRange = 1.35f;
        protected float AttackDamage = 12f;
        protected float DetectRange = 9f;

        private const float WindupTime = 0.6f;
        private const float AttackCooldown = 1.6f;
        private const float StunTime = 0.8f;

        private float stateTimer;
        private float cooldownTimer;
        private Transform playerHead;

        /// <summary>報酬の上書き（-1なら通常通り）。訓練ダミーはXP0にする</summary>
        public int ExpReward = -1;
        public int GoldReward = -1;

        public event Action<EnemyBase> OnDeath;
        public event Action<float> OnDamaged;

        protected virtual void Awake()
        {
            Hp = MaxHp;
        }

        protected virtual void Start()
        {
            var cam = Camera.main;
            if (cam != null) playerHead = cam.transform;
        }

        /// <summary>チュートリアル用：動かず攻撃もしないダミー化</summary>
        public void SetPassive(float hp)
        {
            DisplayName = "訓練ダミー";
            DetectRange = 0f;
            MoveSpeed = 0f;
            AttackDamage = 0f;
            MaxHp = hp;
            Hp = hp;
        }

        /// <summary>訓練ダミー用：満タンにして復活</summary>
        public void Revive()
        {
            Hp = MaxHp;
            SetState(EnemyState.Idle);
        }

        /// <summary>Dungeon Scaling：リーダーレベルと人数で強化</summary>
        public void ApplyScaling(int leaderLevel, int partySize)
        {
            float scale = 1f + (leaderLevel - 1) * 0.08f + (partySize - 1) * 0.35f;
            MaxHp *= scale;
            Hp = MaxHp;
            AttackDamage *= 1f + (leaderLevel - 1) * 0.05f;
        }

        protected virtual void Update()
        {
            if (State == EnemyState.Dead || playerHead == null) return;
            cooldownTimer -= Time.deltaTime;

            Vector3 toPlayer = playerHead.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            switch (State)
            {
                case EnemyState.Idle:
                    if (dist < DetectRange) SetState(EnemyState.Chase);
                    break;

                case EnemyState.Chase:
                    FaceTowards(toPlayer);
                    if (dist > AttackRange)
                    {
                        transform.position += toPlayer.normalized * MoveSpeed * Time.deltaTime;
                        OnChaseMove();
                    }
                    else if (cooldownTimer <= 0f)
                    {
                        SetState(EnemyState.Windup);
                    }
                    break;

                case EnemyState.Windup:
                    FaceTowards(toPlayer);
                    OnWindup(1f - stateTimer / WindupTime);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        SetState(EnemyState.Attack);
                        PerformAttack(dist);
                    }
                    break;

                case EnemyState.Attack:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f) SetState(EnemyState.Chase);
                    break;

                case EnemyState.Stunned:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f) SetState(EnemyState.Chase);
                    break;
            }
        }

        private void SetState(EnemyState next)
        {
            State = next;
            stateTimer = next switch
            {
                EnemyState.Windup => WindupTime,
                EnemyState.Attack => 0.45f,
                EnemyState.Stunned => StunTime,
                _ => 0f,
            };
            OnStateChanged(next);
        }

        private void PerformAttack(float dist)
        {
            cooldownTimer = AttackCooldown;
            var status = PlayerStatus.Instance;
            if (status == null || dist > AttackRange + 0.35f) return;

            status.TakeDamage(AttackDamage, out bool parried);
            if (parried)
            {
                TakeDamage(30f);
                if (State != EnemyState.Dead) SetState(EnemyState.Stunned);
                OnParried();
            }
        }

        public void TakeDamage(float amount)
        {
            if (State == EnemyState.Dead) return;
            Hp -= amount;
            OnDamaged?.Invoke(amount);
            if (Hp <= 0f)
            {
                SetState(EnemyState.Dead);
                OnDeath?.Invoke(this);
                var gm = GameManager.Instance;
                if (gm != null)
                {
                    gm.AddExp(ExpReward >= 0 ? ExpReward : (IsElite ? 75 : 25));
                    gm.AddGold(GoldReward >= 0 ? GoldReward : (IsElite ? 120 : 40));
                }
            }
        }

        private void FaceTowards(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 5f);
        }

        // 見た目側のフック
        protected virtual void OnStateChanged(EnemyState state) { }
        protected virtual void OnChaseMove() { }
        protected virtual void OnWindup(float ratio) { }
        protected virtual void OnParried() { }
    }
}
