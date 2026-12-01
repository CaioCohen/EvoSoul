using System.Collections.Generic;
using UnityEngine;

/// <summary>Replenishes each defeated NPC after a normally distributed delay.</summary>
public sealed class ProfaneNpcSpawner : MonoBehaviour
{
    [SerializeField] private GameObject npcTemplate;
    [SerializeField, Range(1, 10)] private int population = 10;
    [SerializeField] private float radius = 10f;
    [SerializeField, Min(0f)] private float meanRespawnSeconds = 600f;
    [SerializeField, Min(0f)] private float respawnStandardDeviation = 30f;
    private GameObject[] slots;
    private long[] deadlines;
    private string keyPrefix;
    private bool initialized;

    public void Configure(GameObject template, int activePopulation, float spawnRadius)
    {
        npcTemplate = template;
        population = Mathf.Clamp(activePopulation, 1, 10);
        radius = Mathf.Max(1f, spawnRadius);
    }

    private void Update()
    {
        if (npcTemplate == null) return;
        if (!initialized)
        {
            initialized = true;
            keyPrefix = StageWorldTimers.Key(this, "npc-slot");
            slots = new GameObject[population];
            deadlines = new long[population];
            for (int i = 0; i < population; i++)
            {
                deadlines[i] = StageWorldTimers.Read(SlotKey(i));
                if (deadlines[i] == 0 || deadlines[i] <= StageWorldTimers.Now)
                {
                    if (deadlines[i] != 0) StageWorldTimers.Clear(SlotKey(i));
                    deadlines[i] = 0;
                    Spawn(i);
                }
            }
        }
        for (int i = 0; i < population; i++)
        {
            var npc = slots[i];
            if (deadlines[i] != 0 && StageWorldTimers.Now >= deadlines[i] && (npc == null || !npc.activeSelf))
            {
                if (npc != null) Destroy(npc);
                StageWorldTimers.Clear(SlotKey(i)); deadlines[i] = 0; slots[i] = null;
                Spawn(i);
            }
        }
    }

    private string SlotKey(int i) => keyPrefix + ":" + i;

    private void Spawn(int slot)
    {
        Vector2 point = Random.insideUnitCircle * radius;
        var npc = Instantiate(npcTemplate, transform);
        npc.transform.position = transform.position + new Vector3(point.x, 0f, point.y);
        npc.name = "ProfaneWanderer";
        npc.SetActive(true);
        slots[slot] = npc;
        var target = npc.GetComponent<StageDropletNpcTarget>();
        if (target != null) target.DefeatStarted += ignored => {
            if (deadlines[slot] == 0)
                deadlines[slot] = StageWorldTimers.Schedule(SlotKey(slot), ProfaneRespawnTiming.Sample(meanRespawnSeconds, respawnStandardDeviation));
        };
    }
}
