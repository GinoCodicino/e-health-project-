using UnityEngine;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(Npc))]
public class MayorTalkPose : MonoBehaviour
{
    [SerializeField] private float handAmount = 0.06f; // ampiezza delle mani
    [SerializeField] private float handSpeed = 3f;     // velocità delle mani

    private Npc npc;
    private AlluvioneSpeakerC groupAnimation;
    private Transform spine, head, handL, handR;
    private Quaternion spineRot, headRot, normalRotation;
    private Vector3 spinePos, handLPos, handRPos;
    private Quaternion handLRot, handRRot;
    private bool inDialogue, speaking;

    private void Awake()
    {
        npc = GetComponent<Npc>();
        groupAnimation = GetComponent<AlluvioneSpeakerC>();

        CubeRig bones = CubeRig.Find(transform);
        spine = bones.Spine;
        head = bones.Head;
        handL = bones.HandLeft;
        handR = bones.HandRight;

        spinePos = spine.localPosition; spineRot = spine.localRotation;
        headRot = head.localRotation;
        handLPos = handL.localPosition; handLRot = handL.localRotation;
        handRPos = handR.localPosition; handRRot = handR.localRotation;
        normalRotation = transform.rotation;
    }

    private void OnEnable()
    {
        npc.DialogueStarted += Begin;
        npc.DialogueEnded += End;
        DialogueRunner.LineShown += OnLine;
    }

    private void OnDisable()
    {
        npc.DialogueStarted -= Begin;
        npc.DialogueEnded -= End;
        DialogueRunner.LineShown -= OnLine;
    }

    private void Begin()
    {
        inDialogue = true;
        speaking = false;
        if (groupAnimation != null) groupAnimation.enabled = false;
    }

    private void End()
    {
        inDialogue = false;
        ResetPose();
        transform.rotation = normalRotation; // torna verso il gruppo
        if (groupAnimation != null) groupAnimation.enabled = true;
    }

    private void OnLine(DialogueLine line, bool npcSpeaking)
    {
        if (inDialogue) speaking = npcSpeaking;
    }

    private void LateUpdate()
    {
        if (!inDialogue)
        {
            normalRotation = transform.rotation;
            return;
        }

        ResetPose(); // testa ferma, dritta verso di te

        if (!speaking) return;
        float a = Mathf.Sin(Time.time * handSpeed) * handAmount;
        float b = Mathf.Sin(Time.time * handSpeed + 1.8f) * handAmount;
        handL.localPosition = handLPos + new Vector3(0f, a, a * 0.5f);
        handR.localPosition = handRPos + new Vector3(0f, b, b * 0.5f);
    }

    private void ResetPose()
    {
        spine.localPosition = spinePos; spine.localRotation = spineRot;
        head.localRotation = headRot;
        handL.localPosition = handLPos; handL.localRotation = handLRot;
        handR.localPosition = handRPos; handR.localRotation = handRRot;
    }
}