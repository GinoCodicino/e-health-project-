using UnityEngine;

[RequireComponent(typeof(Npc))]
public class MayorTalkPose : MonoBehaviour
{
    private Npc npc;
    private AlluvioneSpeakerC groupAnimation;
    private Quaternion normalRotation;
    private bool inDialogue;

    private void Awake()
    {
        npc = GetComponent<Npc>();
        groupAnimation = GetComponent<AlluvioneSpeakerC>();
        normalRotation = transform.rotation;
    }

    private void OnEnable()
    {
        npc.DialogueStarted += Begin;
        npc.DialogueEnded += End;
    }

    private void OnDisable()
    {
        npc.DialogueStarted -= Begin;
        npc.DialogueEnded -= End;
    }

    private void LateUpdate()
    {
        // ricorda com'era girato prima che gli parlassi
        if (!inDialogue) normalRotation = transform.rotation;
    }

    private void Begin()
    {
        inDialogue = true;
        if (groupAnimation != null) groupAnimation.enabled = false;
    }

    private void End()
    {
        inDialogue = false;
        transform.rotation = normalRotation;
        if (groupAnimation != null) groupAnimation.enabled = true;
    }
}