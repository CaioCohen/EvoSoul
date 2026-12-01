using UnityEngine;
using System.Collections;

/// <summary>A one-time positive-energy target whose visual changes in place.</summary>
public sealed class StagePurifiablePlant : StageInteractionTarget
{
    [SerializeField] private GameObject corruptedVisual;
    [SerializeField] private GameObject purifiedVisual;
    [SerializeField] private string interactionLabel = "Golpear";
    [SerializeField] private bool allowRecorruption = true;
    [SerializeField, Min(0f)] private float meanRecorruptionSeconds = 600f;
    [SerializeField, Min(0f)] private float recorruptionStandardDeviation = 30f;
    public override StageInteractionAction InteractionAction => StageInteractionAction.Attack;
    public string InteractionLabel => string.IsNullOrWhiteSpace(interactionLabel) ? "Golpear" : interactionLabel;
    public GameObject CorruptedVisual => corruptedVisual;
    public GameObject PurifiedVisual => purifiedVisual;
    private string timerKey;
    private long renewalDue;

    protected override void Awake()
    {
        base.Awake();
        timerKey = StageWorldTimers.Key(this, "plant");
        renewalDue = StageWorldTimers.Read(timerKey);
        if (renewalDue > StageWorldTimers.Now)
        {
            if (corruptedVisual != null) corruptedVisual.SetActive(false);
            if (purifiedVisual != null) purifiedVisual.SetActive(true);
            SetAvailability(false);
        }
        else if (renewalDue != 0) { StageWorldTimers.Clear(timerKey); renewalDue = 0; }
    }

    public void Configure(GameObject corrupted, GameObject purified, string prompt = "Golpear")
    {
        corruptedVisual = corrupted;
        purifiedVisual = purified;
        interactionLabel = prompt;
        if (corruptedVisual != null) corruptedVisual.SetActive(true);
        if (purifiedVisual != null) purifiedVisual.SetActive(false);
    }

    public bool TryPurify(StageEnergyLedger ledger)
    {
        if (ledger == null || corruptedVisual == null || purifiedVisual == null || !TryReserveInteraction())
            return false;
        if (!ledger.TryAward(RewardSourceId, StageEnergyKind.Positive))
        {
            ReleaseInteractionReservation();
            return false;
        }
        if (!TryClaimReward())
        {
            Debug.LogError("Plant reward was awarded but the reservation could not be claimed.", this);
            return false;
        }
        corruptedVisual.SetActive(false);
        purifiedVisual.SetActive(true);
        if (allowRecorruption)
            renewalDue = StageWorldTimers.Schedule(timerKey, ProfaneRespawnTiming.Sample(meanRecorruptionSeconds, recorruptionStandardDeviation));
        return true;
    }

    private void Update()
    {
        if (renewalDue == 0 || StageWorldTimers.Now < renewalDue || corruptedVisual == null || purifiedVisual == null) return;
        StageWorldTimers.Clear(timerKey); renewalDue = 0;
        purifiedVisual.SetActive(false);
        corruptedVisual.SetActive(true);
        ResetForNewInteraction();
    }
}
