using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GrowingUp
{
    /// <summary>
    /// Controller tutorial for the CHILD. Each moment has a zone around its object (the start of the path
    /// for walking, the teddy, mushrooms, dandelions, the stones at the log, the river stones, the bush
    /// tunnel, the berries). A hint appears only when the player is inside the zone and has stood still
    /// (body moved less than 5 cm) for 3 s without doing the action. It stays about 6 s (long enough to read)
    /// and disappears at once when the action is done or the player leaves the zone; a done moment never
    /// shows again. Nothing shows
    /// during the intro, so the first hint (walking) comes a few seconds after the mother's line.
    /// Main quests win over side quests when zones overlap; otherwise the nearest object wins.
    ///
    /// The hint is a small framed card with a "HINT" title pinned to the top-right corner of the screen
    /// (head-locked, child of the eye camera, part of the PLAYER). Story lines (mother's voice, inner monologue) stay in the
    /// middle (Subtitles). Controls on this rig (Meta Comprehensive Interaction Rig): left stick = walk
    /// (click = run), right stick = turn (click = crouch), A = jump, Grip = grab. Texts are editable here.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class TutorialHints : MonoBehaviour
    {
        public enum Moment { Walk, Teddy, Mushrooms, Dandelion, LogStones, RiverStones, BushTunnel, Berries }

        [System.Serializable]
        public class Hint
        {
            public Moment moment;
            [TextArea(2, 3)] public string text;
            [Tooltip("Zone radius around the nearest target (m, world, measured at the feet).")]
            public float zoneRadius = 1.2f;
            [Tooltip("Main quests win over side quests when two zones overlap.")]
            public bool mainQuest;
            public bool enabled = true;
            [System.NonSerialized] public bool done;
        }

        public Hint[] hints = Defaults();

        [Header("When to show")]
        [Tooltip("Seconds the player must stand still in the zone before the hint appears.")]
        public float stillSeconds = 3f;
        [Tooltip("Body movement (m, world) that counts as moving and restarts the timer.")]
        public float stillDistance = 0.05f;
        [Tooltip("Extra radius before an active zone counts as left (stops flicker at the edge).")]
        public float exitMargin = 0.15f;
        [Tooltip("Walking is done once the body is this far (m) from the start.")]
        public float walkDoneDistance = 1f;

        [Header("Card (corner of the view)")]
        public string title = "HINT";
        [Tooltip("Where the card's top-right corner is pinned on the screen (viewport: 0,0 = bottom-left, " +
                 "1,1 = top-right). Worked out from the eye camera every frame, so it always sits in the top-right " +
                 "corner of the view. Lower the numbers if the lens edge cuts it off in the headset.")]
        public Vector2 screenCorner = new Vector2(0.94f, 0.94f);
        [Tooltip("Distance of the card from the eyes (m at adult size, scaled with the body like the subtitles).")]
        public float cardDistance = 0.9f;
        [Tooltip("Headset only: width/height of the comfortable view the corner is taken from (the very edge of the " +
                 "lenses is blurry). In the editor the Game view's own shape is used.")]
        public float visibleAspect = 1.5f;
        [Tooltip("Card width (m at adult size, 0.9 m from the eyes).")]
        public float cardWidth = 0.42f;
        public Color frameColour = new Color(1f, 0.82f, 0.45f, 0.95f);
        public Color backgroundColour = new Color(0.09f, 0.08f, 0.07f, 1f);
        public Color titleColour = new Color(1f, 0.82f, 0.45f, 1f);
        public Color textColour = Color.white;
        public float fadeInSeconds = 0.35f;
        [Tooltip("Seconds a hint stays on screen (enough to read it). It comes back only after leaving the zone " +
                 "and standing still in it again.")]
        public float showSeconds = 6f;

        public static Hint[] Defaults() => new[]
        {
            new Hint { moment = Moment.Walk, mainQuest = true, zoneRadius = 1.5f,
                text = "Push the left thumbstick forward to walk." },
            new Hint { moment = Moment.Teddy, zoneRadius = 1.0f,
                text = "Hold Grip to grab the teddy bear." },
            new Hint { moment = Moment.Mushrooms, zoneRadius = 0.8f,
                text = "Reach out with your hand to touch the glowing mushrooms." },
            new Hint { moment = Moment.Dandelion, zoneRadius = 1.0f,
                text = "Hold Grip to grab the flower, and bring it close to your face to blow it." },
            new Hint { moment = Moment.LogStones, mainQuest = true, zoneRadius = 1.5f,
                text = "Hold Grip on a stone and drag it next to the log. Then press A to jump onto it and over." },
            new Hint { moment = Moment.RiverStones, mainQuest = true, zoneRadius = 1.5f,
                text = "Press A while moving to jump across the stones." },
            new Hint { moment = Moment.BushTunnel, mainQuest = true, zoneRadius = 1.5f,
                text = "Walk into the low tunnel to crawl through the bush." },
            new Hint { moment = Moment.Berries, mainQuest = true, zoneRadius = 1.6f,
                text = "Hold Grip to grab a berry, and bring it close to your face to eat it." },
        };

        // ------------------------------------------------------------------ targets (found at start)
        Transform _introStation;
        TeddyToy _teddy;
        GlowMushrooms[] _glow;
        readonly List<Transform> _shrooms = new List<Transform>();
        Dandelion[] _dandelions;
        LogCrossing _log;
        RiverCrossing _river;
        BushTunnel _bush;
        BerryBush _berries;

        // ------------------------------------------------------------------ state
        RectTransform _card;
        Camera _cam;
        CanvasGroup _group;
        TextMeshProUGUI _body, _title;
        Hint _active;
        string _messageTitle, _message;
        Vector3 _stillRef;
        float _stillTime, _shownAt, _messageUntil;
        bool _shown, _expired;

        public Hint Active => _active;
        public bool Shown => _shown;
        public static TutorialHints Instance { get; private set; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// Shows any message on the same corner card (e.g. the choice at the end), for any age, overriding the
        /// tutorial until ClearMessage() - or for "seconds" only (0 = until cleared).
        public void ShowMessage(string cardTitle, string text, float seconds = 0f)
        {
            if (_message == text && _messageTitle == cardTitle) return;
            _messageTitle = cardTitle; _message = text;
            _messageUntil = seconds > 0f ? Time.time + seconds : 0f;
            _active = null; _stillTime = 0f;
            if (_card == null) return;
            _title.text = cardTitle; _body.text = text;
            _group.alpha = 0f; _shown = true;
            _card.gameObject.SetActive(true);
        }

        public void ClearMessage()
        {
            if (_message == null) return;
            _message = _messageTitle = null;
            Hide();
        }

        void Start()
        {
            var story = StoryManager.Instance;
            if (story != null) _introStation = story.SpawnFor(StoryStep.Intro);
            _teddy = FindAnyObjectByType<TeddyToy>(FindObjectsInactive.Include);
            _glow = FindObjectsByType<GlowMushrooms>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var g in _glow)
                foreach (Transform c in g.transform)
                    if (c.GetComponentInChildren<MeshRenderer>() != null || c.GetComponentInChildren<SkinnedMeshRenderer>() != null)
                        _shrooms.Add(c); // real mushrooms only (not the sparkle effect parked at the origin)
            _dandelions = FindObjectsByType<Dandelion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _log = FindAnyObjectByType<LogCrossing>(FindObjectsInactive.Include);
            _river = FindAnyObjectByType<RiverCrossing>(FindObjectsInactive.Include);
            _bush = FindAnyObjectByType<BushTunnel>(FindObjectsInactive.Include);
            _berries = FindAnyObjectByType<BerryBush>(FindObjectsInactive.Include);
            BuildCard();
        }

        // ------------------------------------------------------------------ the card
        /// Builds the card under the eye camera: a world-space canvas (1 unit = 1 mm at adult size), a thin
        /// coloured frame, a dark background, the "HINT" title and the hint text. It grows with the text.
        /// Drawn over the world so leaves or the log never cover it.
        void BuildCard()
        {
            var age = AgeController.Instance;
            Transform eye = age != null ? age.Head : null;
            if (eye == null) { Debug.LogWarning("[TutorialHints] No eye camera found."); return; }

            var go = new GameObject("TutorialHintCard", typeof(RectTransform));
            go.transform.SetParent(eye, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            _group = go.AddComponent<CanvasGroup>();
            _group.interactable = false; _group.blocksRaycasts = false;
            _card = (RectTransform)go.transform;
            _card.pivot = new Vector2(1f, 1f); // its top-right corner is the pinned point
            _card.sizeDelta = new Vector2(cardWidth * 1000f, 100f);
            _card.localScale = Vector3.one * 0.001f;
            _cam = eye.GetComponent<Camera>();
            PinToCorner();


            // frame = the card's own image; the background sits inside it, 3 px in
            var frame = go.AddComponent<Image>();
            frame.color = frameColour; frame.material = OnTop(4000); frame.raycastTarget = false;
            var outer = go.AddComponent<VerticalLayoutGroup>();
            outer.padding = new RectOffset(3, 3, 3, 3);
            outer.childControlWidth = outer.childControlHeight = true;
            outer.childForceExpandWidth = true; outer.childForceExpandHeight = false;
            var fit = go.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bgGo = new GameObject("Background", typeof(RectTransform));
            bgGo.transform.SetParent(go.transform, false);
            var bg = bgGo.AddComponent<Image>();
            bg.color = backgroundColour; bg.material = OnTop(4001); bg.raycastTarget = false;
            var inner = bgGo.AddComponent<VerticalLayoutGroup>();
            inner.padding = new RectOffset(20, 20, 12, 18);
            inner.spacing = 4f;
            inner.childControlWidth = inner.childControlHeight = true;
            inner.childForceExpandWidth = true; inner.childForceExpandHeight = false;

            TMP_FontAsset font = null;
            var sub = Subtitles.Instance;
            if (sub != null && sub.text != null) font = sub.text.font;
            _title = Label(bgGo.transform, "Title", font, 24f, titleColour, FontStyles.Bold);
            _title.text = title;
            _title.characterSpacing = 12f;
            _body = Label(bgGo.transform, "Text", font, 32f, textColour, FontStyles.Normal);
            _body.textWrappingMode = TextWrappingModes.Normal;

            go.SetActive(false);
        }

        static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font, float size, Color colour, FontStyles style)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var t = g.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size; t.color = colour; t.fontStyle = style;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.raycastTarget = false;
            // draw over the world, like the card
            var m = t.fontMaterial;
            m.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            m.renderQueue = 4002;
            return t;
        }

        /// UI material drawn over the world. Each layer gets its own queue (frame, background, text) so
        /// they always draw in that order.
        static Material OnTop(int queue)
        {
            var m = new Material(Canvas.GetDefaultCanvasMaterial()) { name = "HintCard (on top " + queue + ")" };
            m.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            m.renderQueue = queue;
            return m;
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (_message != null)
            {
                if (_messageUntil > 0f && Time.time > _messageUntil) { ClearMessage(); return; }
                if (_card != null && _group.alpha < 1f)
                    _group.alpha = Mathf.Min(1f, _group.alpha + Time.deltaTime / Mathf.Max(0.01f, fadeInSeconds));
                return;
            }
            var age = AgeController.Instance;
            var story = StoryManager.Instance;
            // nothing during the intro (door + mother's line) or once the child grows up
            if (_card == null || age == null || age.Head == null || age.CurrentAge != Age.Child || age.IsTransitioning ||
                (story != null && (story.Is(StoryStep.Intro) || story.Reached(StoryStep.GrowingUp))))
            {
                SetActiveHint(null);
                return;
            }

            Vector3 feet = Feet(age);
            foreach (var h in hints) if (!h.done && IsDone(h.moment, feet)) h.done = true;

            // the zone the player is in: main quests first, then the nearest object
            Hint best = null; float bestDist = float.MaxValue; bool bestMain = false;
            foreach (var h in hints)
            {
                if (!h.enabled || h.done) continue;
                float dist = ZoneDistance(h.moment, feet);
                float r = h.zoneRadius + (h == _active ? exitMargin : 0f);
                if (dist > r) continue;
                bool better = best == null || (h.mainQuest && !bestMain) || (h.mainQuest == bestMain && dist < bestDist);
                if (better) { best = h; bestDist = dist; bestMain = h.mainQuest; }
            }
            if (best != _active) { SetActiveHint(best); _stillRef = feet; }
            if (_active == null) return;

            // standing still? (body only: looking around moves the head several cm on its own)
            if ((feet - _stillRef).magnitude > stillDistance) { _stillRef = feet; _stillTime = 0f; }
            else _stillTime += Time.deltaTime;

            if (!_shown && !_expired && _stillTime >= stillSeconds) Show();
            if (_shown && Time.time - _shownAt > showSeconds) { Hide(); _expired = true; } // read it, then it goes
            if (_shown && _group.alpha < 1f)
                _group.alpha = Mathf.Min(1f, _group.alpha + Time.deltaTime / Mathf.Max(0.01f, fadeInSeconds));
        }

        void LateUpdate()
        {
            if (_card != null && _card.gameObject.activeSelf) PinToCorner();
        }

        /// Puts the card's top-right corner in the top-right corner of what the player actually sees.
        /// The view is the LEFT eye's frustum (the eye whose right edge is the narrow, nasal one, so the card is
        /// seen by both eyes; it is also the eye the editor's Game view mirrors). Its height is limited to a
        /// window of "visibleAspect": in the editor that is the Game view, which shows the whole eye width and
        /// crops the top and bottom; in the headset a comfortable area (the lens edges are blurry).
        void PinToCorner()
        {
            if (_card == null) return;
            float l = -1.1f, r = 1.1f, b = -1.1f, t = 1.1f; // tangents of the view edges (fallback ~48 deg)
            if (_cam != null)
            {
                Matrix4x4 P = _cam.stereoEnabled ? _cam.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left) : _cam.projectionMatrix;
                l = (-1f + P.m02) / P.m00; r = (1f + P.m02) / P.m00;
                b = (-1f + P.m12) / P.m11; t = (1f + P.m12) / P.m11;
            }
            float aspect = Application.isEditor ? (float)Screen.width / Mathf.Max(1, Screen.height) : visibleAspect;
            float cy = (t + b) * 0.5f;
            float halfH = Mathf.Min((t - b) * 0.5f, (r - l) * 0.5f / Mathf.Max(0.5f, aspect));
            float x = Mathf.Lerp(l, r, screenCorner.x);
            float y = cy + halfH * (2f * screenCorner.y - 1f);
            Vector3 local = new Vector3(x, y, 1f) * cardDistance; // eye-anchor space (scaled with the body)
            _card.localPosition = local;
            _card.localRotation = Quaternion.identity; // flat to the screen, like a HUD: never tilts or swims
        }

        void SetActiveHint(Hint h)
        {
            if (_active == h) return;
            _active = h;
            _stillTime = 0f;
            _expired = false;
            Hide();
        }

        void Show()
        {
            _shown = true;
            _shownAt = Time.time;
            _title.text = title;
            _body.text = _active.text;
            _group.alpha = 0f;
            _card.gameObject.SetActive(true);
        }

        void Hide()
        {
            _shown = false;
            if (_card != null) _card.gameObject.SetActive(false);
        }

        static Vector3 Feet(AgeController age)
        {
            var cc = age.character;
            if (cc != null) return cc.Pose.position + Vector3.down * (cc.Height * 0.5f);
            Vector3 h = age.Head.position; h.y = 0f; return h;
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ------------------------------------------------------------------ per moment
        bool IsDone(Moment m, Vector3 feet)
        {
            var story = StoryManager.Instance;
            switch (m)
            {
                case Moment.Walk:
                    if (story != null && story.Reached(StoryStep.River)) return true;
                    return _introStation != null && Flat(feet, _introStation.position) > walkDoneDistance;
                case Moment.Teddy: return _teddy == null || _teddy.Played;
                case Moment.Mushrooms:
                    if (_glow == null) return true;
                    foreach (var g in _glow) if (g != null && g.Touches > 0) return true;
                    return false;
                case Moment.Dandelion:
                    if (_dandelions == null) return true;
                    foreach (var d in _dandelions) if (d != null && d.Blown) return true;
                    return false;
                case Moment.LogStones: return _log == null || _log.Crossed;
                case Moment.RiverStones: return _river == null || _river.Crossed;
                case Moment.BushTunnel: return _bush == null || _bush.Passed;
                case Moment.Berries: return _berries == null || _berries.Eaten;
            }
            return true;
        }

        /// Flat distance from the feet to the nearest object of that moment (MaxValue = not available now).
        float ZoneDistance(Moment m, Vector3 feet)
        {
            float dist = float.MaxValue;
            var story = StoryManager.Instance;
            switch (m)
            {
                case Moment.Walk:
                    if (_introStation == null || (story != null && !story.Reached(StoryStep.Log))) break;
                    dist = Flat(feet, _introStation.position);
                    break;
                case Moment.Teddy:
                    if (_teddy != null && _teddy.gameObject.activeInHierarchy) dist = Flat(feet, _teddy.Centre);
                    break;
                case Moment.Mushrooms:
                    foreach (var t in _shrooms) Nearest(t != null && t.gameObject.activeInHierarchy, t, feet, ref dist);
                    break;
                case Moment.Dandelion:
                    if (_dandelions == null) break;
                    foreach (var d in _dandelions)
                        Nearest(d != null && !d.Blown && d.head != null && d.gameObject.activeInHierarchy, d != null ? d.head : null, feet, ref dist);
                    break;
                case Moment.LogStones:
                    if (_log == null || _log.rocks == null || feet.z > _log.logZ) break; // only on the near side of the log
                    foreach (var r in _log.rocks) Nearest(r != null, r != null ? r.transform : null, feet, ref dist);
                    break;
                case Moment.RiverStones:
                    if (_river == null || _river.respawnPoint == null || feet.z > _river.riverZ + _river.halfWidth) break;
                    dist = Flat(feet, _river.respawnPoint.position);
                    break;
                case Moment.BushTunnel:
                    if (_bush == null || feet.z > _bush.exitZ) break;
                    dist = Flat(feet, new Vector3(_bush.pathX, 0f, _bush.entranceZ));
                    break;
                case Moment.Berries:
                    if (_berries == null || !_berries.Revealed || _berries.berries == null) break;
                    foreach (var b in _berries.berries)
                        Nearest(b != null && !b.Locked && b.gameObject.activeInHierarchy, b != null ? b.transform : null, feet, ref dist);
                    break;
            }
            return dist;
        }

        static void Nearest(bool ok, Transform t, Vector3 feet, ref float dist)
        {
            if (!ok) return;
            float d = Flat(feet, t.position);
            if (d < dist) dist = d;
        }
    }
}
