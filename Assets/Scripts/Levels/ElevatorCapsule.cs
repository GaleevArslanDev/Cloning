using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[RequireComponent(typeof(Animator))]
public sealed class ElevatorCapsule : MonoBehaviour
{
    public enum CapsuleMode { Start, Finish }
    [SerializeField] private CapsuleMode mode;
    [SerializeField] private AnimationClip openingClip, closingClip;
    [SerializeField, Min(0f)] private float startupDelay = 0.25f;
    [SerializeField, Min(0.1f)] private float openingRadius = 3.5f;
    [SerializeField, Min(0.1f)] private float openingSpeed = 3.5f, closingSpeed = 1.5f;

    public enum CapsuleState { Closed, Opening, Opened, Closing, FinishLocked }
    public CapsuleState State { get; private set; }

    private PlayableGraph graph;
    private AnimationClipPlayable opening, closing;
    private Transform player;
    private float progress;
    private bool targetOpen, approachEnabled;

    private void Awake()
    {
        graph = PlayableGraph.Create(name);
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var output = AnimationPlayableOutput.Create(graph, "Door", GetComponent<Animator>());
        var mixer = AnimationMixerPlayable.Create(graph, 2);
        opening = AnimationClipPlayable.Create(graph, openingClip);
        closing = AnimationClipPlayable.Create(graph, closingClip);
        graph.Connect(opening, 0, mixer, 0);
        graph.Connect(closing, 0, mixer, 1);
        // Both curves describe the same travel. A fixed blend gives the same pose
        // at each progress value even when the player reverses direction.
        mixer.SetInputWeight(0, 0.5f);
        mixer.SetInputWeight(1, 0.5f);
        output.SetSourcePlayable(mixer);
        graph.Play();
        Sample();
    }

    private void Sample()
    {
        // The door retracts below the platform as CapsuleOpen advances.
        opening.SetTime(progress * openingClip.length);
        closing.SetTime((1.0 - progress) * closingClip.length);
        graph.Evaluate(0f);
    }

    public IEnumerator OpenAtStart()
    {
        if (mode != CapsuleMode.Start || State != CapsuleState.Closed) yield break;
        if (startupDelay > 0f) yield return new WaitForSeconds(startupDelay);
        targetOpen = true;
        while (progress < 1f) yield return null;
    }

    public void EnableApproach(Transform realPlayer)
    {
        player = realPlayer;
        approachEnabled = mode == CapsuleMode.Finish && player != null && State != CapsuleState.FinishLocked;
    }

    public void Seal()
    {
        if (mode != CapsuleMode.Finish) return;
        State = CapsuleState.FinishLocked;
        approachEnabled = false;
        targetOpen = false;
    }

    public bool IsClosed => progress <= 0f;

    private void Update()
    {
        if (approachEnabled && player != null)
            targetOpen = (player.position - transform.position).sqrMagnitude <= openingRadius * openingRadius;

        float target = targetOpen ? 1f : 0f;
        if (progress == target) return;
        float rate = targetOpen ? openingSpeed / openingClip.length : closingSpeed / closingClip.length;
        progress = Mathf.MoveTowards(progress, target, Mathf.Max(0.01f, rate) * Time.deltaTime);
        Sample();
        if (State != CapsuleState.FinishLocked)
        {
            if (IsClosed) State = CapsuleState.Closed;
            else if (progress >= 1f) State = CapsuleState.Opened;
            else State = targetOpen ? CapsuleState.Opening : CapsuleState.Closing;
        }
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
