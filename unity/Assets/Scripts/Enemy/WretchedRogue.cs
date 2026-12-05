namespace ReLynestra.Enemy
{
    /// <summary>Catacombsの通常敵。エリート版はHP300・一回り大きい</summary>
    public class WretchedRogue : EnemyBase
    {
        public void Init(bool elite)
        {
            IsElite = elite;
            DisplayName = elite ? "Elite Wretched Rogue" : "Wretched Rogue";
            MaxHp = elite ? 300f : 100f;
            AttackDamage = elite ? 18f : 12f;
            MoveSpeed = elite ? 1.7f : 1.5f;
        }
    }
}
