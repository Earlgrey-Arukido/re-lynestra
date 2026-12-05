namespace ReLynestra.Enemy
{
    /// <summary>Catacombsの通常敵。エリート版はHP300・一回り大きい</summary>
    public class WretchedRogue : EnemyBase
    {
        public void Init(bool elite)
        {
            IsElite = elite;
            DisplayName = elite ? "Elite Wretched Rogue" : "Wretched Rogue";
            MaxHp = elite ? 800f : 350f;
            AttackDamage = elite ? 24f : 16f;
            MoveSpeed = elite ? 1.7f : 1.5f;
        }
    }
}
