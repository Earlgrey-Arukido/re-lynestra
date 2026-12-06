using System;
using UnityEngine;
using ReLynestra.Core;

namespace ReLynestra.Player
{
    /// <summary>プレイヤーのHP/スタミナ/ガード状態</summary>
    public class PlayerStatus : MonoBehaviour
    {
        public static PlayerStatus Instance { get; private set; }

        public float MaxHp { get; private set; } = 250f;
        public float Hp { get; private set; } = 250f;
        public float MaxStamina { get; private set; } = 100f;
        public float Stamina { get; private set; } = 100f;

        public bool IsGuarding { get; private set; }
        public float GuardStartedAt { get; private set; } = -99f;

        /// <summary>ガード消費：0.6秒で10%</summary>
        private const float GuardDrainPerSecond = 10f / 0.6f;
        private const float StaminaRegenPerSecond = 12f;
        /// <summary>パリィ判定：ガード開始からこの秒数以内</summary>
        public const float ParryWindow = 0.35f;

        public event Action OnHpChanged;
        public event Action<bool> OnGuardBlocked;
        public event Action OnDeath;

        private void Awake()
        {
            Instance = this;
            var gm = Core.GameManager.Instance;
            if (gm != null)
            {
                MaxHp = 250f + (gm.Save.Level - 1) * 10f;
                Hp = MaxHp;
                gm.OnLevelUp += OnLevelUp;
            }
        }

        private void OnLevelUp(int level)
        {
            MaxHp += 10f;
            Hp = MaxHp;
            OnHpChanged?.Invoke();
        }

        private void Update()
        {
            if (IsGuarding)
            {
                Stamina -= GuardDrainPerSecond * Time.deltaTime;
                if (Stamina <= 0f)
                {
                    Stamina = 0f;
                    EndGuard();
                }
            }
            else
            {
                Stamina = Mathf.Min(MaxStamina,
                    Stamina + StaminaRegenPerSecond * Time.deltaTime);
            }
        }

        public bool TryStartGuard()
        {
            if (IsGuarding) return true;
            if (Stamina <= 0f) return false;
            IsGuarding = true;
            GuardStartedAt = Time.time;
            return true;
        }

        public void EndGuard() => IsGuarding = false;

        public bool IsParryTiming =>
            IsGuarding && Time.time - GuardStartedAt < ParryWindow;

        /// <summary>ダメージを受ける。ガード中は無効化、パリィ成立ならtrueを返す</summary>
        public bool TakeDamage(float amount, out bool parried)
        {
            parried = IsParryTiming;
            if (IsGuarding)
            {
                OnGuardBlocked?.Invoke(parried);
                return false;
            }
            Hp -= amount;
            OnHpChanged?.Invoke();
            if (Hp <= 0f) OnDeath?.Invoke();
            return true;
        }

        public void Heal(float amount)
        {
            Hp = Mathf.Min(MaxHp, Hp + amount);
            OnHpChanged?.Invoke();
        }
    }
}
