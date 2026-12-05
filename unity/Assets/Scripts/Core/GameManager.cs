using System;
using UnityEngine;

namespace ReLynestra.Core
{
    /// <summary>
    /// ゲーム全体の管理役。状態遷移とセーブデータの窓口。
    /// 各モジュールはここを経由して連携し、直接参照し合わない。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public SaveData Save { get; private set; }
        public Area CurrentArea { get; private set; } = Area.Tutorial;
        public Difficulty CurrentDifficulty { get; private set; } = Difficulty.Easy;
        public int LivesRemaining { get; private set; } = 6;

        public event Action<Area> OnAreaChanged;
        public event Action<int> OnLevelUp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Save = SaveData.Load();
        }

        public void SetArea(Area area)
        {
            CurrentArea = area;
            OnAreaChanged?.Invoke(area);
        }

        public void SetDifficulty(Difficulty difficulty) => CurrentDifficulty = difficulty;

        public void AddExp(int amount)
        {
            if (Save.Level >= SaveData.LevelCap) return;
            Save.Exp += amount;
            while (Save.Exp >= Save.ExpToNext && Save.Level < SaveData.LevelCap)
            {
                Save.Exp -= Save.ExpToNext;
                Save.Level++;
                OnLevelUp?.Invoke(Save.Level);
            }
            Save.Save();
        }

        public void AddGold(int amount)
        {
            Save.Gold += amount;
            Save.Save();
        }

        public bool SpendGold(int amount)
        {
            if (Save.Gold < amount) return false;
            Save.Gold -= amount;
            Save.Save();
            return true;
        }
    }
}
