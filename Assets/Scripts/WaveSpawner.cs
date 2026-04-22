using System.Collections;
using UnityEngine;

public enum BossKind { None, Cyclone, Stomper }

public class WaveSpawner : MonoBehaviour
{
    public Vector2 arenaSize = new Vector2(50f, 50f);
    public Transform player;
    public int baseEnemiesPerWave = 3;
    public float timeBetweenWaves = 4f;
    public float spawnInterval = 0.4f;
    public float minSpawnDistanceFromPlayer = 12f;
    public float enemyHP = 30f;

    public bool finite = false;
    public int totalWaves = 5;

    public float raidScaleInterval = 30f;
    public float raidHpPerStep = 10f;
    public int raidExtraEnemiesPerStep = 1;

    [Range(0f, 1f)] public float abilityCardDropChance = 0.06f;
    public float cycloneBossHP = 220f;
    public float stomperBossHP = 260f;

    public int CurrentWave { get; private set; }
    public int EnemiesAlive { get; private set; }
    public float NextWaveIn { get; private set; }
    public bool AllWavesCleared { get; private set; }
    public BossKind IncomingBoss { get; private set; }

    float runStartTime;

    void Start()
    {
        runStartTime = Time.time;
        StartCoroutine(RunWaves());
    }

    BossKind BossForWave(int wave)
    {
        if (finite)
        {
            if (wave == 3) return BossKind.Cyclone;
            if (wave == totalWaves) return BossKind.Stomper;
            return BossKind.None;
        }
        if (wave >= 3 && wave % 3 == 0)
            return (wave / 3) % 2 == 1 ? BossKind.Cyclone : BossKind.Stomper;
        return BossKind.None;
    }

    IEnumerator RunWaves()
    {
        yield return new WaitForSeconds(2f);
        while (true)
        {
            if (player == null) yield break;
            if (finite && CurrentWave >= totalWaves) { AllWavesCleared = true; yield break; }

            CurrentWave++;
            IncomingBoss = BossForWave(CurrentWave);

            int step = Mathf.FloorToInt((Time.time - runStartTime) / raidScaleInterval);
            int count = baseEnemiesPerWave + (CurrentWave - 1) * 2 + (finite ? 0 : step * raidExtraEnemiesPerStep);
            float hpForWave = enemyHP + (finite ? 0f : step * raidHpPerStep);

            if (IncomingBoss != BossKind.None)
                SpawnBoss(IncomingBoss);

            for (int i = 0; i < count; i++)
            {
                if (player == null) yield break;
                SpawnRegularEnemy(hpForWave);
                yield return new WaitForSeconds(spawnInterval);
            }

            while (EnemiesAlive > 0 && player != null) yield return null;
            if (player == null) yield break;

            IncomingBoss = BossKind.None;
            if (finite && CurrentWave >= totalWaves) { AllWavesCleared = true; yield break; }

            NextWaveIn = timeBetweenWaves;
            while (NextWaveIn > 0f)
            {
                NextWaveIn -= Time.deltaTime;
                yield return null;
            }
        }
    }

    Vector3 RandomEdgePosition()
    {
        float hx = arenaSize.x * 0.5f - 2.5f;
        float hz = arenaSize.y * 0.5f - 2.5f;
        Vector3 pos = Vector3.zero;
        for (int tries = 0; tries < 12; tries++)
        {
            pos = new Vector3(Random.Range(-hx, hx), 1.2f, Random.Range(-hz, hz));
            if (player == null) break;
            if (Vector3.Distance(pos, player.position) >= minSpawnDistanceFromPlayer) break;
        }
        return pos;
    }

    void SpawnRegularEnemy(float hpForWave)
    {
        var db = PrefabDatabase.Instance;
        if (db == null) return;

        var pos = RandomEdgePosition();

        int kind = Random.Range(0, 3);
        GameObject prefab;
        ResourceType lootType;
        int lootAmount;
        switch (kind)
        {
            case 0:
                prefab = db.enemyGrunt;
                lootType = ResourceType.Arrow; lootAmount = 2;
                break;
            case 1:
                prefab = db.enemyShielder;
                lootType = ResourceType.Crystal; lootAmount = 1;
                break;
            default:
                prefab = db.enemySniper;
                lootType = ResourceType.Shard; lootAmount = 1;
                break;
        }

        var enemy = Instantiate(prefab, pos, Quaternion.identity);
        enemy.GetComponent<EnemyBase>().SetPlayer(player);

        ConfigureEnemy(enemy, hpForWave, lootType, lootAmount, abilityCardDropChance, bossBonus: false);
    }

    void SpawnBoss(BossKind kind)
    {
        var db = PrefabDatabase.Instance;
        if (db == null) return;

        var pos = RandomEdgePosition();
        var prefab = kind == BossKind.Cyclone ? db.bossCyclone : db.bossStomper;
        var boss = Instantiate(prefab, pos, Quaternion.identity);
        boss.GetComponent<EnemyBase>().SetPlayer(player);

        float hp = kind == BossKind.Cyclone ? cycloneBossHP : stomperBossHP;
        ConfigureEnemy(boss, hp, ResourceType.Shard, 5, 1f, bossBonus: true);
    }

    void ConfigureEnemy(GameObject enemy, float hpValue, ResourceType lootType, int lootAmount,
        float cardDropChance, bool bossBonus)
    {
        var loot = enemy.GetComponent<Loot>();
        if (loot != null) { loot.type = lootType; loot.amount = lootAmount; }

        var hp = enemy.GetComponent<Health>();
        if (hp != null)
        {
            hp.Init(hpValue);
            hp.OnDeath += h => OnEnemyDeath(h, cardDropChance, bossBonus);
        }

        EnemiesAlive++;
    }

    void OnEnemyDeath(Health h, float cardDropChance, bool bossBonus)
    {
        EnemiesAlive--;
        if (GameStats.Instance != null) GameStats.Instance.RegisterKill();

        var loot = h.GetComponent<Loot>();
        if (loot != null)
        {
            for (int i = 0; i < loot.amount; i++)
            {
                var offset = new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f));
                ResourceDrop.Spawn(h.transform.position + offset, loot.type, 1, player);
            }
        }

        if (bossBonus)
        {
            for (int i = 0; i < 3; i++)
            {
                var o = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                ResourceDrop.Spawn(h.transform.position + o, ResourceType.Crystal, 1, player);
            }
            for (int i = 0; i < 15; i++)
            {
                var o = new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f));
                ResourceDrop.Spawn(h.transform.position + o, ResourceType.Arrow, 1, player);
            }
            for (int i = 0; i < 2; i++)
            {
                var o = new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f));
                AbilityCardDrop.Spawn(h.transform.position + o, player);
            }
            SkinDrop.Spawn(h.transform.position, player);
        }
        else if (cardDropChance > 0f && Random.value < cardDropChance)
        {
            AbilityCardDrop.Spawn(h.transform.position, player);
        }
    }
}
