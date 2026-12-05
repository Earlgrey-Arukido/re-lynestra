using UnityEngine;
using ReLynestra.Player;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 刀。片手/両手持ち替え、鞘、居合（Y）、Void Slash（第2スキル）。
    /// 両手剣の派生として、速さと抜刀に振る。
    /// </summary>
    public class Katana : WeaponBase
    {
        public override WeaponType Type => WeaponType.Katana;

        public bool IsHeld { get; private set; }
        public bool TwoHanded { get; private set; }
        public bool IsSheathed { get; private set; }
        public float IaidoCharge { get; private set; }
        public bool IaidoArmed { get; private set; }

        private const float IaidoChargeTime = 3f;
        private const float IaidoWindow = 3f;
        private float iaidoTimer;

        private void Update()
        {
            if (IsSheathed)
            {
                IaidoCharge = Mathf.Min(1f, IaidoCharge + Time.deltaTime / IaidoChargeTime);
            }
            if (IaidoArmed)
            {
                iaidoTimer -= Time.deltaTime;
                if (iaidoTimer <= 0f) IaidoArmed = false;
            }
        }

        public void OnGrab(bool twoHanded)
        {
            IsHeld = true;
            TwoHanded = twoHanded;
            if (IsSheathed) Draw();
        }

        public void OnRelease() => IsHeld = false;

        public void Sheathe()
        {
            IsSheathed = true;
            IaidoCharge = 0f;
        }

        private void Draw()
        {
            IsSheathed = false;
            if (IaidoCharge >= 1f)
            {
                IaidoArmed = true;
                iaidoTimer = IaidoWindow;
            }
            IaidoCharge = 0f;
        }

        /// <summary>居合が乗った一撃は1.5倍、消費する</summary>
        public override float SwingDamage(float tipSpeed)
        {
            float damage = base.SwingDamage(tipSpeed);
            if (damage > 0f && IaidoArmed)
            {
                damage *= 1.5f;
                IaidoArmed = false;
            }
            return damage;
        }

        /// <summary>Y：居合（鞘チャージ表示用）</summary>
        public override void SkillY() { }

        /// <summary>第2スキル Void Slash：前方を斬り上げてスタン</summary>
        public override void SkillB()
        {
            // 実装はEnemyモジュール連携時に追加
        }
    }
}
