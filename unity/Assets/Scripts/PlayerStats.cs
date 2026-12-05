using UnityEngine;

/// <summary>プレイヤーのHP／スタミナ。ガードでスタミナ20%消費、時間回復。</summary>
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }
    public float Hp { get; private set; } = 100f;
    public float MaxHp { get; private set; } = 100f;

    public void LevelUpHeal(float bonusMaxHp)
    {
        MaxHp += bonusMaxHp;
        Hp = MaxHp;
    }

    public void Heal(float amount)
    {
        Hp = Mathf.Min(MaxHp, Hp + amount);
    }
    public float Stamina { get; private set; } = 100f;
    public float MaxStamina => 100f;
    public bool IsGuarding { get; set; }
    public float GuardStartedAt { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("PlayerStats");
        go.AddComponent<PlayerStats>();
    }

    private void Awake() => Instance = this;

    private void Update()
    {
        if (IsGuarding)
        {
            // ガード中は0.6秒で10%ずつ削れる
            Stamina -= (10f / 0.6f) * Time.deltaTime;
            if (Stamina <= 0f)
            {
                Stamina = 0f;
                IsGuarding = false;
            }
        }
        else
        {
            Stamina = Mathf.Min(MaxStamina, Stamina + 12f * Time.deltaTime);
        }
    }

    /// <summary>ガード開始（消費はガード中の継続ドレイン）</summary>
    public bool TryStartGuard()
    {
        if (IsGuarding) return true;
        if (Stamina <= 0f) return false;
        IsGuarding = true;
        GuardStartedAt = Time.time;
        return true;
    }

    public void EndGuard() => IsGuarding = false;

    /// <summary>被ダメージ。ガード中は無効化（パリィ判定は今後ここに）</summary>
    public void TakeDamage(float amount)
    {
        if (IsGuarding) return;
        Hp = Mathf.Max(0f, Hp - amount);
    }
}
