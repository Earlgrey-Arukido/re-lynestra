using UnityEngine;

namespace ReLynestra.Combat
{
    public enum WeaponType
    {
        Katana, Daggers, Claymore, Gloves, Staff, Scepter,
        Scythe, Sword, Spear, Axe, Bow, Amulet,
    }

    public enum Grade { F, D, C, B, A, S, SS, SSS }

    /// <summary>
    /// 全武器の基底。装備でモーションセットが変わる本家仕様を踏襲。
    /// スキルは4つ（X/Y/B/A）、4番目が特殊技。Ultは与ダメージで溜まる。
    /// </summary>
    public abstract class WeaponBase : MonoBehaviour
    {
        public abstract WeaponType Type { get; }
        public Grade Grade { get; set; } = Grade.C;
        public float BaseDamage { get; set; } = 20f;

        public float UltGauge { get; private set; }
        public const float UltMax = 100f;
        public bool UltReady => UltGauge >= UltMax;

        /// <summary>振り速度からダメージを決める（VR式）</summary>
        public virtual float SwingDamage(float tipSpeed)
        {
            if (tipSpeed < 2.5f) return 0f;
            return Mathf.Min(80f, tipSpeed * 6f) * (BaseDamage / 20f);
        }

        public void AddUltCharge(float damageDealt)
        {
            UltGauge = Mathf.Min(UltMax, UltGauge + damageDealt * 0.5f);
        }

        public bool ConsumeUlt()
        {
            if (!UltReady) return false;
            UltGauge = 0f;
            return true;
        }

        // スキル（各武器で実装）
        public virtual void SkillX() { }
        public virtual void SkillY() { }
        public virtual void SkillB() { }
        public virtual void SkillA() { }
        public virtual void Ultimate() { }
    }
}
