using System.Collections;
using UnityEngine;

public sealed class CelestialFruitPlant : StageInteractionTarget
{
    [SerializeField] private GameObject leaves;
    [SerializeField] private GameObject fruiting;
    private string timerKey;
    private long renewalDue;
    protected override void Awake()
    {
        base.Awake();
        timerKey = StageWorldTimers.Key(this, "celestial-fruit");
        renewalDue = StageWorldTimers.Read(timerKey);
        if (renewalDue > StageWorldTimers.Now)
        {
            if (leaves != null) leaves.SetActive(false);
            if (fruiting != null) fruiting.SetActive(true);
            SetAvailability(false);
        }
        else if (renewalDue != 0) { StageWorldTimers.Clear(timerKey); renewalDue = 0; }
    }
    public override StageInteractionAction InteractionAction => StageInteractionAction.Eat;
    public void Configure(GameObject leafVisual, GameObject fruitVisual)
    {
        leaves = leafVisual; fruiting = fruitVisual;
        leaves.SetActive(true); fruiting.SetActive(false);
    }
    public bool TryGrow(StageEnergyLedger ledger)
    {
        if (ledger == null || leaves == null || fruiting == null || !TryReserveInteraction()) return false;
        if (!ledger.TryAward(RewardSourceId, StageEnergyKind.Positive)) { ReleaseInteractionReservation(); return false; }
        if (!TryClaimReward()) return false;
        leaves.SetActive(false); fruiting.SetActive(true);
        renewalDue = StageWorldTimers.Schedule(timerKey, ProfaneRespawnTiming.Sample(600f, 30f));
        CelestialGrowthVfx.Play(transform.position);
        StartCoroutine(GrowAndRenew());
        return true;
    }
    private IEnumerator GrowAndRenew()
    {
        var items = fruiting.GetComponentsInChildren<Transform>(true);
        var fruits = System.Array.FindAll(items, t => t.name.ToLowerInvariant().Contains("fruit") && t != fruiting.transform);
        var scales = new Vector3[fruits.Length];
        for (int i = 0; i < fruits.Length; i++) { scales[i] = fruits[i].localScale; fruits[i].localScale = Vector3.zero; }
        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            for (int i = 0; i < fruits.Length; i++) if (fruits[i] != null) fruits[i].localScale = scales[i] * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed));
            yield return null;
        }
        for (int i = 0; i < fruits.Length; i++) if (fruits[i] != null) fruits[i].localScale = scales[i];
    }
    private void Update()
    {
        if (renewalDue == 0 || StageWorldTimers.Now < renewalDue || leaves == null || fruiting == null) return;
        StageWorldTimers.Clear(timerKey); renewalDue = 0;
        fruiting.SetActive(false); leaves.SetActive(true); ResetForNewInteraction();
    }
}
