using UnityEngine;

[CreateAssetMenu(fileName = "NewPlayer", menuName = "PokeGoal/PlayerStats")]
public class PlayerStats : ScriptableObject
{
    [Header("Identyfikacja")]
    public string playerName = "Zawodnik";
    public Sprite portrait;
    public Color teamColor = Color.white;

    [Header("Punkty życia")]
    public int maxHP = 100;
    [HideInInspector] public int currentHP;

    [Header("Statystyki bazowe (1–100)")]
    [Range(1, 100)] public int speed      = 50;
    [Range(1, 100)] public int shooting   = 50;
    [Range(1, 100)] public int passing    = 50;
    [Range(1, 100)] public int dribbling  = 50;
    [Range(1, 100)] public int defense    = 50;

    [Header("Tackle / Wślizg")]
    [Range(1, 100)] public int tackleStrength = 50; // Ile HP zabiera tacklem
    [Range(0f, 5f)] public float tackleCooldown = 2f; // Sekundy między tacklem

    [Header("Poziom")]
    public int level = 1;
    public int experience = 0;
    public int experienceToNextLevel = 100;

    // Wartości przeliczone na liczby używane przez silnik
    public float MoveSpeed     => 3f + (speed     / 100f) * 4f;    // 3–7 u/s
    public float ShootForce    => 5f + (shooting  / 10f) * 10f;   // 5–15
    public float ControlRadius => 0.4f + (dribbling / 100f) * 0.6f; // 0.4–1.0
    public float TackleSpeed   => 10f + (speed    / 100f) * 5f;    // 10–15 u/s (dash wślizgu)

    // Ile HP zabiera wślizg: base 10 + tackleStrength
    public int TackleDamage => 10 + Mathf.RoundToInt(tackleStrength / 100f * 25f); // 10–35 HP

    public void ResetHP() => currentHP = maxHP;

    public void TakeDamage(int amount)
    {
        currentHP = Mathf.Max(0, currentHP - amount);
        if (currentHP == 0)
            Debug.Log($"{playerName} jest wyczerpany!");
    }

    // Prędkość zredukowana gdy mało HP
    public float EffectiveMoveSpeed()
    {
        float hpRatio = (float)currentHP / maxHP;
        // Poniżej 30% HP – do 30% wolniejszy
        float penalty = hpRatio < 0.3f ? 0.7f + hpRatio : 1f;
        return MoveSpeed * penalty;
    }

    public void AddExperience(int amount)
    {
        experience += amount;
        if (experience >= experienceToNextLevel)
            LevelUp();
    }

    private void LevelUp()
    {
        level++;
        experience -= experienceToNextLevel;
        experienceToNextLevel = Mathf.RoundToInt(experienceToNextLevel * 1.5f);
        maxHP            += Random.Range(5, 11);
        speed            = Mathf.Min(100, speed          + Random.Range(1, 4));
        shooting         = Mathf.Min(100, shooting        + Random.Range(1, 4));
        defense          = Mathf.Min(100, defense         + Random.Range(1, 3));
        tackleStrength   = Mathf.Min(100, tackleStrength  + Random.Range(1, 3));
        Debug.Log($"{playerName} → Poziom {level}! maxHP: {maxHP}");
    }
}