using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// An animal on the road that the player has to name. It plays a run animation,
/// or, for models without animations, does a simple gallop bounce.
/// </summary>
public class AnimalObstacle : MonoBehaviour
{
    public enum Verdict { Waiting, Listening, Passed, Failed }

    public string Word;
    public float Height = 1.4f;
    public Verdict State = Verdict.Waiting;
    public bool Crossed;
    public bool ChaserJumped;
    public float HalfLength = 0.6f;   // half the animal's length along the road
    public float FleeSide = 1f;

    Transform _model;          // holder: scaled and placed so the animal stands on the road
    Vector3 _modelBasePos;
    Quaternion _modelBaseRot;
    bool _bounce, _autoFit;
    float _phase, _fitHeight;
    int _fitFrames;            // frames left before the final fit
    PlayableGraph _graph;

    /// <summary>How the model's run animation is started (all empty = gallop bounce).</summary>
    public struct RunAnimation
    {
        public AnimationClip Clip;    // play this clip directly
        public string State;          // or: play this state of the model's own animator controller
        public string Parameters;     // and/or: set these floats on its controller, e.g. "Vert=1,State=1"
        public float Speed;
    }

    /// <summary>
    /// Put a model under this animal: rotate it to face the player, scale it to the given height,
    /// stand it on the road and start it running.
    /// </summary>
    public void SetModel(GameObject prefab, float height, float yRotation, bool autoFit, RunAnimation run,
                         Material materialOverride = null)
    {
        // The model goes inside a holder: animations may move the model's own root,
        // so sizing and placing are done on the holder.
        _model = new GameObject("Model").transform;
        _model.SetParent(transform, false);
        _model.localRotation = Quaternion.Euler(0, yRotation, 0);
        var inst = Instantiate(prefab, _model).transform;
        inst.localPosition = Vector3.zero;
        inst.localRotation = Quaternion.identity;
        // Switch off the pack's own scripts and colliders: some packs make the animal walk around
        // with the arrow keys and fall with gravity, which drops it through the road.
        foreach (var m in inst.GetComponentsInChildren<MonoBehaviour>(true)) m.enabled = false;
        foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) { rb.isKinematic = true; rb.useGravity = false; }
        foreach (var r in _model.GetComponentsInChildren<Renderer>())
        {
            if (materialOverride != null)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = materialOverride;
                r.sharedMaterials = mats;
            }
            // exact size every frame (needed to measure it, and stops it vanishing at screen edges)
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }

        float speed = run.Speed > 0 ? run.Speed : 1f;
        var animator = _model.GetComponentInChildren<Animator>();
        bool ownController = animator != null && animator.runtimeAnimatorController != null &&
                             (!string.IsNullOrEmpty(run.State) || !string.IsNullOrEmpty(run.Parameters));
        if (ownController)
        {
            animator.applyRootMotion = false; // run on the spot
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = speed;
            if (!string.IsNullOrEmpty(run.Parameters))
                foreach (var pair in run.Parameters.Split(','))
                {
                    var kv = pair.Split('=');
                    if (kv.Length == 2 && float.TryParse(kv[1].Trim(), System.Globalization.NumberStyles.Float,
                                                         System.Globalization.CultureInfo.InvariantCulture, out var v))
                        animator.SetFloat(kv[0].Trim(), v);
                }
            if (!string.IsNullOrEmpty(run.State)) animator.Play(run.State, 0, Random.value);
            animator.Update(0f);
        }
        else if (run.Clip != null)
        {
            if (animator == null) animator = inst.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var playable = AnimationPlayableUtilities.PlayClip(animator, run.Clip, out _graph);
            playable.SetSpeed(speed);
            _graph.Evaluate(0f);
        }
        else
        {
            if (animator != null) animator.enabled = false; // a controller would only play idle
            _bounce = true;
        }

        _autoFit = autoFit;
        _fitHeight = height;
        _modelBaseRot = _model.localRotation;
        _phase = Random.value * 10f;
        Fit();
        if (Application.isPlaying)
        {
            // Measure again once the animation has really posed the model (animals appear far away
            // in the fog, so the adjustment isn't noticeable).
            _fitFrames = 3;
        }
    }

    void Fit()
    {
        if (!_autoFit) { _modelBasePos = _model.localPosition; return; }
        if (!TryGetBounds(out var b) || b.size.y < 0.001f) { _modelBasePos = _model.localPosition; return; }
        // Scale the holder about its pivot and work out where the bounds go.
        float k = _fitHeight / b.size.y;
        Vector3 pivot = _model.position;
        _model.localScale *= k;
        Vector3 c = pivot + (b.center - pivot) * k;
        float minY = c.y - b.extents.y * k;
        // centre it on the road and stand it on the ground
        _model.position += new Vector3(transform.position.x - c.x, transform.position.y - minY, transform.position.z - c.z);
        _modelBasePos = _model.localPosition;
        HalfLength = Mathf.Clamp(b.extents.z * k, 0.3f, 2.5f);
    }

    bool TryGetBounds(out Bounds b)
    {
        b = default;
        bool any = false;
        foreach (var r in _model.GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
        }
        return any;
    }

    void LateUpdate()
    {
        if (_fitFrames <= 0 || _model == null) return;
        if (--_fitFrames > 0) return;
        _model.localPosition = _modelBasePos; // undo this frame's bounce before measuring
        _model.localRotation = _modelBaseRot;
        Fit();
    }

    void Update()
    {
        if (!_bounce || _model == null) return;
        // A gallop: hop up and down and rock forward and back, a bit faster for small animals.
        float speed = Mathf.Lerp(14f, 8f, Mathf.InverseLerp(0.5f, 2f, Height));
        float t = Time.time * speed + _phase;
        float hop = Mathf.Abs(Mathf.Sin(t)) * Height * 0.12f;
        float rock = Mathf.Sin(t) * 8f;
        _model.localPosition = _modelBasePos + Vector3.up * hop;
        _model.localRotation = _modelBaseRot * Quaternion.Euler(rock, 0, 0);
    }

    void OnDestroy()
    {
        if (_graph.IsValid()) _graph.Destroy();
    }
}
