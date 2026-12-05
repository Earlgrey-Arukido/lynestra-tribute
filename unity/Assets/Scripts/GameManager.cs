using UnityEngine;

/// <summary>ゲーム全体の状態管理とセーブデータ（Coreモジュール）</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum Area { Tutorial, Lobby, Dungeon }
    public Area CurrentArea { get; private set; } = Area.Tutorial;

    // セーブデータ
    public int Level = 1;
    public int Exp = 0;
    public int Gold = 0;
    public int BattlePoints = 0;
    public int Potions = 3;
    public string Difficulty = "Easy";
    public int LivesRemaining = 6;

    public int ExpToNext => Level * 100;
    public float ExpRatio => Mathf.Clamp01((float)Exp / ExpToNext);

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
        Load();
    }

    public void SetArea(Area area)
    {
        CurrentArea = area;
        AudioManager.SetLobbyBgm(area == Area.Lobby);
    }

    public void AddExp(int amount)
    {
        Exp += amount;
        while (Exp >= ExpToNext)
        {
            Exp -= ExpToNext;
            Level++;
            var stats = PlayerStats.Instance;
            if (stats != null) stats.LevelUpHeal(10f);
            AudioManager.PlayCharge();
        }
        Save();
    }

    public void AddGold(int amount)
    {
        Gold += amount;
        Save();
    }

    public bool SpendGold(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        Save();
        return true;
    }

    public void Save()
    {
        PlayerPrefs.SetInt("Level", Level);
        PlayerPrefs.SetInt("Exp", Exp);
        PlayerPrefs.SetInt("Gold", Gold);
        PlayerPrefs.SetInt("BattlePoints", BattlePoints);
        PlayerPrefs.SetInt("Potions", Potions);
        PlayerPrefs.Save();
    }

    private void Load()
    {
        Level = PlayerPrefs.GetInt("Level", 1);
        Exp = PlayerPrefs.GetInt("Exp", 0);
        Gold = PlayerPrefs.GetInt("Gold", 0);
        BattlePoints = PlayerPrefs.GetInt("BattlePoints", 0);
        Potions = PlayerPrefs.GetInt("Potions", 3);
    }
}
