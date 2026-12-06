using UnityEngine;
using ReLynestra.Combat;
using ReLynestra.Enemy;

/// <summary>
/// プロトタイプ流用コード（TutorialGuide）が参照する型の受け口。
/// 中身はRe側の実装（KatanaObject / Sheath / EnemyBase）へ橋渡しするだけ。
/// </summary>
public class KatanaController : MonoBehaviour
{
    private KatanaObject katana;

    private KatanaObject K =>
        katana != null ? katana : (katana = FindObjectOfType<KatanaObject>());

    public bool IsHeld => K != null && K.IsHeld;
    public bool IsSheathed => Sheath.Instance != null && Sheath.Instance.IsSheathed;
    public float SheathCharge =>
        Sheath.Instance != null ? Sheath.Instance.IaidoChargeRatio : 0f;
    public int IaidoHitCount =>
        Sheath.Instance != null ? Sheath.Instance.IaidoHitCount : 0;
}

public class TargetDummy : MonoBehaviour
{
    private EnemyBase enemy;

    public float HpRatio
    {
        get
        {
            if (enemy == null) enemy = GetComponent<EnemyBase>();
            return enemy == null || enemy.MaxHp <= 0f ? 1f : enemy.Hp / enemy.MaxHp;
        }
    }
}
