using UnityEngine;

namespace ReLynestra.Core
{
    /// <summary>セーブデータ（レベル・通貨・所持品）</summary>
    public class SaveData
    {
        public int Level = 1;
        public int Exp = 0;
        public int Gold = 0;
        public int BattlePoints = 0;
        public int EnchantedShards = 0;
        public int HeavenStones = 0;
        public int Potions = 3;

        public const int LevelCap = 60;
        public int ExpToNext => Level * 100;
        public float ExpRatio => Mathf.Clamp01((float)Exp / ExpToNext);

        public void Save()
        {
            PlayerPrefs.SetInt("RL_Level", Level);
            PlayerPrefs.SetInt("RL_Exp", Exp);
            PlayerPrefs.SetInt("RL_Gold", Gold);
            PlayerPrefs.SetInt("RL_BattlePoints", BattlePoints);
            PlayerPrefs.SetInt("RL_EnchantedShards", EnchantedShards);
            PlayerPrefs.SetInt("RL_HeavenStones", HeavenStones);
            PlayerPrefs.SetInt("RL_Potions", Potions);
            PlayerPrefs.Save();
        }

        public static SaveData Load()
        {
            return new SaveData
            {
                Level = PlayerPrefs.GetInt("RL_Level", 1),
                Exp = PlayerPrefs.GetInt("RL_Exp", 0),
                Gold = PlayerPrefs.GetInt("RL_Gold", 0),
                BattlePoints = PlayerPrefs.GetInt("RL_BattlePoints", 0),
                EnchantedShards = PlayerPrefs.GetInt("RL_EnchantedShards", 0),
                HeavenStones = PlayerPrefs.GetInt("RL_HeavenStones", 0),
                Potions = PlayerPrefs.GetInt("RL_Potions", 3),
            };
        }
    }
}
