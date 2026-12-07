// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;
using UnityEngine.Rendering;

public partial class ThroneRoomPresentation
{
    static readonly Color PactCrimson = new Color(1f, 0.15f, 0.19f);
    static readonly Color PactEmber = new Color(1f, 0.45f, 0.23f);
    GameObject bloodPactEffect;
    Material bloodPactMaterial;
    Light bloodPactLight;
    readonly LineRenderer[] pactVeins = new LineRenderer[3];
    LineRenderer pactBladeGlow, pactBladeCore;
    ThroneRoomPactFire pactFire;
    float pactTransferStarted = -100f;

    public void BeginBloodPactTransfer()
    {
        pactTransferStarted = Time.unscaledTime;
        ThroneRoomSound.BloodPact(transform.position + Vector3.up);
        ThroneRoomDuelBurst.GroundWave(transform.position, new Color(1f, 0.12f, 0.25f, 0.77f), 1.48f, 0.64f);
    }

    float BloodPactPoseWeight
    {
        get
        {
            float age = Time.unscaledTime - pactTransferStarted;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.59f, age))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.80f, 2.42f, age)));
        }
    }

    void PoseBloodPactTransfer(float weight)
    {
        if (weight <= 0f || rightHand == null) return;
        Vector3 lift = transform.TransformPoint(new Vector3(0.36f, 1.36f, 0.44f));
        SolveLimb(rightArm, rightForearm, rightHand, Vector3.Lerp(rightHand.position, lift, weight),
            transform.right * 0.44f - Vector3.up);
        if (neck != null)
            neck.rotation = Quaternion.AngleAxis(12f * weight, transform.up)
                * Quaternion.AngleAxis(9f * weight, transform.right) * neck.rotation;
    }

    void UpdateBloodPactVisuals()
    {
        bool active = !mentor && director != null && director.StanceChosen && director.AcceptedPower
            && director.stage == ThroneRoomDirector.ChapterStage.BossFight && heldDagger != null
            && heldDagger.gameObject.activeSelf && rightForearm != null && rightHand != null;
        if (!active)
        {
            HideBloodPactVisuals();
            return;
        }

        if (bloodPactEffect == null) CreateBloodPactVisuals();
        if (!bloodPactEffect.activeSelf) bloodPactEffect.SetActive(true);
        float age = Time.unscaledTime - pactTransferStarted;
        float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.14f, 0.76f, age));
        float ignited = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1.10f, age));
        float pulse = Mathf.Sin(Time.unscaledTime * 5.1f) * 0.12f + 0.88f;
        float flare = Mathf.InverseLerp(0.23f, 0.85f, age) * (1f - Mathf.InverseLerp(0.86f, 1.43f, age));
        float absorbed = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.55f, 2.07f, age))
            * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.11f, 2.45f, age)));

        Vector3 wrist = rightHand.position;
        Camera view = Camera.main;
        Vector3 towardView = view != null ? (view.transform.position - wrist).normalized : transform.forward;
        Vector3 alongArm = (wrist - rightForearm.position).normalized;
        Vector3 across = Vector3.Cross(alongArm, towardView).normalized;
        Vector3 origin = rightForearm.position + towardView * 0.073f;
        Vector3 end = wrist + towardView * 0.049f;
        for (int vein = 0; vein < pactVeins.Length; vein++)
        {
            var line = pactVeins[vein];
            float side = vein - 1f;
            for (int point = 0; point < line.positionCount; point++)
            {
                float t = Mathf.Min(reach, point / (float)(line.positionCount - 1));
                float branch = Mathf.Sin(t * Mathf.PI) * (0.026f * side + 0.011f * Mathf.Sin(t * 21f + vein * 2f));
                line.SetPosition(point, Vector3.Lerp(origin, end, t) + across * branch);
            }
            float brightness = Mathf.Max(0.22f, 0.85f * flare) * pulse;
            line.startColor = WithAlpha(PactCrimson, 0.47f * brightness);
            line.endColor = WithAlpha(PactEmber, brightness);
        }

        Vector3 bladeFace = heldDagger.forward * (Vector3.Dot(heldDagger.forward, towardView) >= 0f ? 0.021f : -0.021f);
        Vector3 bladeStart = heldDagger.position + bladeFace + heldDagger.up * 0.102f;
        Vector3 bladeEnd = bladeStart + heldDagger.up * (0.46f * ignited);
        pactBladeGlow.SetPosition(0, bladeStart);
        pactBladeGlow.SetPosition(1, bladeEnd);
        for (int point = 0; point < pactBladeCore.positionCount; point++)
        {
            float step = Mathf.Min(ignited, point / (float)(pactBladeCore.positionCount - 1));
            float kink = Mathf.Sin(step * Mathf.PI) * Mathf.Sin(step * 16f) * 0.013f;
            pactBladeCore.SetPosition(point, bladeStart + heldDagger.up * (step * 0.46f) + heldDagger.right * kink);
        }
        pactBladeGlow.startColor = WithAlpha(PactCrimson, ignited * pulse * (0.75f + 0.25f * absorbed));
        pactBladeGlow.endColor = WithAlpha(PactCrimson, ignited * pulse * 0.24f);
        pactBladeCore.startColor = WithAlpha(PactEmber, ignited * pulse * 0.80f);
        pactBladeCore.endColor = WithAlpha(PactEmber, 0f);
        bloodPactLight.transform.position = Vector3.Lerp(wrist, (bladeStart + bladeEnd) * 0.5f, ignited);
        bloodPactLight.intensity = ignited * 0.25f + flare * 1.04f + absorbed * 0.58f;
        if (pactFire != null) pactFire.Show(age, view);
    }

    void CreateBloodPactVisuals()
    {
        bloodPactEffect = new GameObject("Hunter Blood Pact");
        bloodPactEffect.transform.SetParent(transform, false);
        pactFire = bloodPactEffect.AddComponent<ThroneRoomPactFire>();
        pactFire.Bind(animator);
        bloodPactMaterial = new Material(Shader.Find("Sprites/Default"));
        for (int vein = 0; vein < pactVeins.Length; vein++)
            pactVeins[vein] = CreatePactLine("Blood vein", 6, 0.017f);
        pactBladeGlow = CreatePactLine("Blood along the blade", 2, 0.032f);
        pactBladeCore = CreatePactLine("Blade ember", 5, 0.010f);
        var lamp = new GameObject("Pact light");
        lamp.transform.SetParent(bloodPactEffect.transform, false);
        bloodPactLight = lamp.AddComponent<Light>();
        bloodPactLight.type = LightType.Point;
        bloodPactLight.color = PactCrimson;
        bloodPactLight.range = 1.85f;
    }

    LineRenderer CreatePactLine(string label, int points, float width)
    {
        var trace = new GameObject(label).AddComponent<LineRenderer>();
        trace.transform.SetParent(bloodPactEffect.transform, false);
        trace.sharedMaterial = bloodPactMaterial;
        trace.positionCount = points;
        trace.startWidth = width;
        trace.endWidth = width * 0.44f;
        trace.shadowCastingMode = ShadowCastingMode.Off;
        trace.receiveShadows = false;
        return trace;
    }

    void HideBloodPactVisuals()
    {
        if (bloodPactEffect != null && bloodPactEffect.activeSelf) bloodPactEffect.SetActive(false);
    }

    static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
}

}
