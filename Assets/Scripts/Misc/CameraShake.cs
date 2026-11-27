using System.Collections;
using System.Collections.Generic;
using Music.Common;
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class CameraShake : MonoBehaviour {
    public KeyCode key = KeyCode.G;
    public float strengthPerPress = 0.25f;
    [Min(1)] public int maxStacks = 8;
    public float comboWindow = 0.6f;
    public float shakerStrength = 0.5f;
    public float bubnaStrength = 0.5f;
    [Min(0.1f)] public float duration = 0.5f;
    [Min(0.01f)] public float dropTime = 0.06f;
    public float bounceSpeed = 6f;
    public float damping = 9f;
    public int stacks;

    private readonly List<(float start, Vector2 push)> hits = new();
    private float lastPressTime = -100f;

    public void Hit(Voice voice) {
        if (voice == Voice.Shaker) {
            hits.Add((Time.time, Vector2.up * shakerStrength));
        }
        else if (voice == Voice.Bubna) {
            hits.Add((Time.time, Vector2.right * bubnaStrength));
        }
    }

    private void LateUpdate() {
        if (Input.GetKeyDown(key)) {
            bool inCombo = Time.time - lastPressTime <= comboWindow;
            stacks = inCombo ? Mathf.Min(stacks + 1, maxStacks) : 1;
            lastPressTime = Time.time;
        }

        float elapsed = Time.time - lastPressTime;
        if (elapsed > Mathf.Max(comboWindow, duration)) stacks = 0;

        Vector2 total = Vector2.zero;
        if (stacks > 0 && elapsed <= duration)
            total = Vector2.up * (stacks * strengthPerPress * SlamCurve(elapsed));

        for (int i = hits.Count - 1; i >= 0; i--) {
            float age = Time.time - hits[i].start;
            if (age > duration) hits.RemoveAt(i);
            else total += hits[i].push * SlamCurve(age);
        }

        if (total == Vector2.zero) return;

        Vector3 offset = total;
        transform.position += offset;
        StartCoroutine(Restore(offset));
    }

    private float SlamCurve(float time) {
        if (time < dropTime) {
            float progress = time / dropTime;
            return progress * progress;
        }

        float after = time - dropTime;
        float fade = 1f - Mathf.Clamp01(after / Mathf.Max(0.01f, duration - dropTime));
        return Mathf.Cos(2f * Mathf.PI * bounceSpeed * after) * Mathf.Exp(-damping * after) * fade;
    }

    private IEnumerator Restore(Vector3 offset) {
        yield return new WaitForEndOfFrame();
        transform.position -= offset;
    }
}