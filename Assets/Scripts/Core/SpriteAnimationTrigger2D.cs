using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Animation/Sprite Animation Trigger 2D")]
public sealed class SpriteAnimationTrigger2D : MonoBehaviour
{
    [Tooltip("Leave empty to use the Sprite Frame Animator on this object.")]
    [SerializeField] private SpriteFrameAnimator[] targets = Array.Empty<SpriteFrameAnimator>();
    [SerializeField] private bool activateOnEnter = true;
    [SerializeField] private bool reverseOnExit = true;
    [Tooltip("Leave empty to accept any collider.")]
    [SerializeField] private string activatorTag = "Player";

    private readonly HashSet<Collider2D> contacts = new HashSet<Collider2D>();

    private void Awake()
    {
        if ((targets == null || targets.Length == 0) &&
            TryGetComponent(out SpriteFrameAnimator localAnimator))
        {
            targets = new[] { localAnimator };
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || !activateOnEnter || !MatchesActivator(other))
            return;

        if (contacts.Add(other) && contacts.Count == 1)
            Play();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (contacts.Remove(other) && contacts.Count == 0 && reverseOnExit)
            Reverse();
    }

    private void FixedUpdate()
    {
        if (contacts.Count == 0)
            return;

        contacts.RemoveWhere(IsInactive);
        if (contacts.Count == 0 && reverseOnExit)
            Reverse();
    }

    private void OnDisable()
    {
        bool hadContacts = contacts.Count > 0;
        contacts.Clear();
        if (hadContacts && reverseOnExit)
            Reverse();
    }

    public void Play()
    {
        AnimateTargets(true);
    }

    public void Reverse()
    {
        AnimateTargets(false);
    }

    private bool MatchesActivator(Collider2D other)
    {
        if (other == null)
            return false;

        if (string.IsNullOrEmpty(activatorTag) || other.tag == activatorTag)
            return true;

        Rigidbody2D body = other.attachedRigidbody;
        return body != null && body.tag == activatorTag;
    }

    private static bool IsInactive(Collider2D contact)
    {
        return contact == null || !contact.enabled || !contact.gameObject.activeInHierarchy;
    }

    private void AnimateTargets(bool forward)
    {
        if (targets == null)
            return;

        foreach (SpriteFrameAnimator target in targets)
        {
            if (target == null)
                continue;

            if (forward)
                target.PlayForward();
            else
                target.PlayBackward();
        }
    }
}

