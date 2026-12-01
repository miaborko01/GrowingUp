using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GrowingUp
{
    /// <summary>
    /// Interaction guidance: colour-coded contextual hints, guiding glows and audio feedback.
    ///  - PURPLE = optional, playful (mushrooms, the dandelion): "Play around!"
    ///  - YELLOW = mandatory tasks (log, river, bush, berries; the adult's bush, river and log).
    /// A hint pops up (with the "Pop Up" sound) when the player comes close to its object or obstacle, only
    /// once, and stays ~6 s; it goes as soon as the task is done or the player walks away. A task's guiding
    /// glow (the rock at the log, the stepping stones, the leaves of the adult's bush, the adult's bridge logs) only lights up
    /// after its hint has appeared, and every glow goes out for good after the first interaction (grab,
    /// touch, step on it). After the adult's bush hint the bush also bounces open and shut a little. The "Level Complete" sound plays once when the CHILD finishes a mandatory task
    /// (log, river, bush) - never for the adult. Falling into the river shows a warning.
    /// The child's words are playful and curious; the adult's are short and neutral.
    ///
    /// The card is pinned to the top-right corner of the view (head-locked, drawn over everything). Story
    /// lines (mother, monologue, question) stay in the middle (Subtitles). EndingSequence uses ShowMessage().
    /// Controls (Meta Comprehensive Interaction Rig): left stick = walk, A = jump, Grip = grab.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class TutorialHints : MonoBehaviour
    {
        public enum Moment { Walk, Mushrooms, Dandelion, Log, River, Bush, Berries, AdultBush, AdultRiver, AdultLog }
        public enum Kind { Optional, Mandatory }

        [System.Serializable]
        public class Guide
        {
            public Moment moment;
            public Kind kind;
            [TextArea(2, 4)] public string text;
            [Tooltip("Shows when the player comes this close (m) to the object / obstacle.")]
            public float zoneRadius = 1.5f;
            public bool enabled = true;
            [System.NonSerialized] public bool shown;
        }

        const string Ctl = "\n<size=78%><color=#D8D8D8>";
        const string CtlEnd = "</color></size>";

        public Guide[] guides = Defaults();

        public static Guide[] Defaults() => new[]
        {
            // child: playful, curious
            new Guide { moment = Moment.Walk, kind = Kind.Mandatory, zoneRadius = 1.5f,
                text = "Let's go explore!" + Ctl + "Walk: Push the left thumbstick forward." + CtlEnd },
            new Guide { moment = Moment.Mushrooms, kind = Kind.Optional, zoneRadius = 1.2f, text = "Play around!" },
            new Guide { moment = Moment.Dandelion, kind = Kind.Optional, zoneRadius = 1.5f, text = "Play around!" },
            new Guide { moment = Moment.Log, kind = Kind.Mandatory, zoneRadius = 1.8f,
                text = "Grab something to help you climb over!" + Ctl + "Grab: Press the grip button." + CtlEnd },
            new Guide { moment = Moment.River, kind = Kind.Mandatory, zoneRadius = 1.6f,
                text = "Let's hop across the rocks!" + Ctl + "Jump: Press A." + CtlEnd },
            new Guide { moment = Moment.Bush, kind = Kind.Mandatory, zoneRadius = 2f,
                text = "What's hiding in there? Let's crawl through!" },
            new Guide { moment = Moment.Berries, kind = Kind.Mandatory, zoneRadius = 1.6f,
                text = "Taste a magic berry!" + Ctl + "Grab one and bring it to your mouth." + CtlEnd },
            // adult: short, neutral, task-oriented
            new Guide { moment = Moment.AdultBush, kind = Kind.Mandatory, zoneRadius = 2.2f, text = "Pass through the bush." },
            new Guide { moment = Moment.AdultRiver, kind = Kind.Mandatory, zoneRadius = 2f, text = "Cross the river." },
            new Guide { moment = Moment.AdultLog, kind = Kind.Mandatory, zoneRadius = 2f, text = "Step over the branch." },
        };

        [Header("River warning (child falls in)")]
        public string warningTitle = "CAREFUL!";
        [TextArea(2, 3)] public string warningText = "Be careful! It's fun, but it can be dangerous too!";

        [Header("Sounds")]
        [Tooltip("Audio/SFX_HintPopUp.mp3 - every time a hint appears.")]
        public AudioClip popUpClip;
        [Range(0f, 1f)] public float popUpVolume = 0.8f;
        [Tooltip("Audio/SFX_LevelComplete.mp3 - once per mandatory task the child completes (log, river, bush).")]
        public AudioClip levelCompleteClip;
        [Range(0f, 1f)] public float levelCompleteVolume = 1f;

        [Header("Timing")]
        [Tooltip("Seconds a hint stays on screen (enough to read it).")]
        public float showSeconds = 6f;
        [Tooltip("Seconds after the intro before the walking hint.")]
        public float walkHintDelay = 1.5f;
        [Tooltip("Walking is done once the body is this far (m) from the start.")]
        public float walkDoneDistance = 1f;

        [Header("Card (corner of the view)")]
        public string title = "HINT";
        public Color optionalColour = new Color(0.74f, 0.5f, 1f, 1f);
        public Color mandatoryColour = new Color(1f, 0.84f, 0.25f, 1f);
        [Tooltip("Where the card's top-right corner is pinned on the screen (viewport: 0,0 = bottom-left, " +
                 "1,1 = top-right). Lower the numbers if the lens edge cuts it off in the headset.")]
        public Vector2 screenCorner = new Vector2(0.94f, 0.94f);
        [Tooltip("Distance of the card from the eyes (m at adult size, scaled with the body like the subtitles).")]
        public float cardDistance = 0.9f;
        [Tooltip("Headset only: width/height of the comfortable view the corner is taken from. In the editor the " +
                 "Game view's own shape is used.")]
        public float visibleAspect = 1.5f;
        [Tooltip("Card width (m at adult size, 0.9 m from the eyes).")]
        public float cardWidth = 0.42f;
        [Tooltip("Frame colour of messages that aren't hints (the final choice).")]
        public Color frameColour = new Color(1f, 0.82f, 0.45f, 0.95f);
        public Color backgroundColour = new Color(0.09f, 0.08f, 0.07f, 1f);
        public Color textColour = Color.white;
        public float fadeInSeconds = 0.35f;

        // ------------------------------------------------------------------ the world (found at start)
        Transform _introStation;
        GlowMushrooms _pathShrooms;
        Dandelion[] _dandelions;
        LogCrossing _log;
        RiverCrossing _river;
        RiverBridge _bridge;
        BushTunnel _bush;
        BerryBush _berries;
        readonly List<Transform> _stones = new List<Transform>();
        readonly List<GameObject> _adultBushGlow = new List<GameObject>(), _adultLogGlow = new List<GameObject>();

        // ------------------------------------------------------------------ state
        RectTransform _card;
        Camera _cam;
        CanvasGroup _group;
        Image _frame;
        TextMeshProUGUI _body, _title;
        AudioSource _pop, _complete;
        Guide _current;
        string _messageTitle, _message;
        float _shownAt, _messageUntil, _walkReadyAt = -1f, _lastWarning = -99f;
        bool _shown, _warning, _logDone, _riverDone, _bushDone;

        public bool Shown => _shown;
        public static TutorialHints Instance { get; private set; }

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_river != null) _river.Fell -= OnFell;
        }

        void Start()
        {
            var story = StoryManager.Instance;
            if (story != null) _introStation = story.SpawnFor(StoryStep.Intro);
            foreach (var g in FindObjectsByType<GlowMushrooms>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (g.interactive != null && g.interactive.Length > 0) _pathShrooms = g;
            _dandelions = FindObjectsByType<Dandelion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _log = FindAnyObjectByType<LogCrossing>(FindObjectsInactive.Include);
            _river = FindAnyObjectByType<RiverCrossing>(FindObjectsInactive.Include);
            _bridge = FindAnyObjectByType<RiverBridge>(FindObjectsInactive.Include);
            _bush = FindAnyObjectByType<BushTunnel>(FindObjectsInactive.Include);
            _berries = FindAnyObjectByType<BerryBush>(FindObjectsInactive.Include);
            foreach (var o in FindObjectsByType<InteractOutline>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (o.name.StartsWith("SteppingStone")) _stones.Add(o.transform);
                if (o.GetComponent<BranchPull>() != null) _adultBushGlow.Add(o.gameObject);
                if (_bridge != null && _bridge.logs != null && System.Array.IndexOf(_bridge.logs, o.GetComponent<GrabbableItem>()) >= 0) _adultLogGlow.Add(o.gameObject);
            }
            if (_river != null) _river.Fell += OnFell;
            if (_log != null) _logDone = _log.Crossed;
            if (_river != null) _riverDone = _river.Crossed;
            if (_bush != null) _bushDone = _bush.Passed;

            _pop = Source("SFX_HintPopUp", popUpClip, popUpVolume);
            _complete = Source("SFX_LevelComplete", levelCompleteClip, levelCompleteVolume);
            BuildCard();
        }

        AudioSource Source(string n, AudioClip clip, float vol)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.clip = clip; s.volume = vol; s.priority = 16;
            return s;
        }

        // ------------------------------------------------------------------ messages (the ending)
        /// Shows any message on the corner card (the ending's hint and choice), overriding the guidance until
        /// ClearMessage() - or for "seconds" only (0 = until cleared). accent = frame/title colour (null = gold).
        public void ShowMessage(string cardTitle, string text, float seconds = 0f, Color? accent = null, bool popSound = false)
        {
            if (_message == text && _messageTitle == cardTitle) return;
            _messageTitle = cardTitle; _message = text;
            _messageUntil = seconds > 0f ? Time.time + seconds : 0f;
            _current = null; _warning = false;
            if (_card == null) return;
            Open(cardTitle, text, accent ?? frameColour);
            if (popSound) Pop();
        }

        public void ClearMessage()
        {
            if (_message == null) return;
            _message = _messageTitle = null;
            Hide();
        }

        /// Yellow card for the ending's teddy hint.
        public Color MandatoryColour => mandatoryColour;

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (_card == null) return;
            if (_shown && _group.alpha < 1f)
                _group.alpha = Mathf.Min(1f, _group.alpha + Time.deltaTime / Mathf.Max(0.01f, fadeInSeconds));
            if (_message != null)
            {
                if (_messageUntil > 0f && Time.time > _messageUntil) ClearMessage();
                return;
            }

            var age = AgeController.Instance;
            var story = StoryManager.Instance;
            if (age == null || age.Head == null || story == null) return;
            bool child = age.CurrentAge == Age.Child && !age.IsTransitioning && !story.Is(StoryStep.Intro) && !story.Reached(StoryStep.GrowingUp);
            bool adult = age.CurrentAge == Age.Adult && !age.IsTransitioning && story.Is(StoryStep.AdultReturn);
            Vector3 feet = Feet(age);

            if (child) { StepOnStones(feet); LevelComplete(); }

            // the card that is up: goes after showSeconds, when its task is done, or when the player walks away
            if (_shown && (_current != null || _warning))
            {
                bool gone = Time.time - _shownAt > showSeconds || (!child && !adult);
                if (_current != null && !gone)
                    gone = Done(_current.moment, feet) || Distance(_current.moment, feet) > _current.zoneRadius + 1.5f;
                if (gone) { Hide(); _current = null; _warning = false; }
            }

            // a new hint (one at a time; a task's hint may replace a playful one that is up)
            if (!child && !adult) return;
            bool walkPending = false; // the walking hint comes first; nothing else before it
            foreach (var g in guides) if (g.moment == Moment.Walk && g.enabled && !g.shown && !Done(Moment.Walk, feet)) walkPending = true;
            foreach (var g in guides)
            {
                if (!g.enabled || g.shown) continue;
                if (child && walkPending && g.moment != Moment.Walk) continue;
                bool forAdult = g.moment >= Moment.AdultBush;
                if (forAdult != adult) continue;
                if (_shown && !(g.kind == Kind.Mandatory && _current != null && _current.kind == Kind.Optional)) break;
                if (Done(g.moment, feet) || Distance(g.moment, feet) > g.zoneRadius) continue;
                ShowGuide(g);
                break;
            }
        }

        void ShowGuide(Guide g)
        {
            g.shown = true;
            _current = g; _warning = false;
            Open(title, g.text, g.kind == Kind.Optional ? optionalColour : mandatoryColour);
            Pop();
            Reveal(g.moment);
        }

        void OnFell()
        {
            if (_message != null || Time.time - _lastWarning < 5f) return;
            _lastWarning = Time.time;
            _current = null; _warning = true;
            Open(warningTitle, warningText, mandatoryColour);
            Pop();
        }

        void Pop() { if (_pop != null && _pop.clip != null) _pop.Play(); }

        /// The task's guiding glow lights up once its hint has appeared.
        void Reveal(Moment m)
        {
            switch (m)
            {
                case Moment.Log:
                    if (_log != null && _log.rocks != null) foreach (var r in _log.rocks) if (r != null) RevealOn(r.gameObject);
                    break;
                case Moment.River: foreach (var s in _stones) RevealOn(s.gameObject); break;
                case Moment.AdultBush:
                    foreach (var g in _adultBushGlow) RevealOn(g);
                    if (_bush != null) _bush.Beckon();
                    break;
                case Moment.AdultRiver: foreach (var g in _adultLogGlow) RevealOn(g); break;
            }
        }

        static void RevealOn(GameObject g)
        {
            foreach (var o in g.GetComponentsInChildren<InteractOutline>(true)) o.Reveal();
            foreach (var h in g.GetComponentsInChildren<ChildHighlight>(true)) h.Reveal();
        }

        /// A stepping stone's glow goes out once the child has stood on it.
        void StepOnStones(Vector3 feet)
        {
            foreach (var s in _stones)
            {
                var o = s.GetComponent<InteractOutline>();
                if (o == null || o.Used) continue;
                var col = s.GetComponent<Collider>();
                if (col == null) continue;
                Bounds b = col.bounds;
                if (feet.x > b.min.x - 0.03f && feet.x < b.max.x + 0.03f && feet.z > b.min.z - 0.03f && feet.z < b.max.z + 0.03f &&
                    feet.y > b.max.y - 0.08f && feet.y < b.max.y + 0.12f)
                {
                    o.MarkUsed();
                    var h = s.GetComponent<ChildHighlight>(); if (h != null) h.MarkUsed();
                }
            }
        }

        /// "Level Complete" once per mandatory task the child finishes (never for the adult).
        void LevelComplete()
        {
            if (_log != null && !_logDone && _log.Crossed) { _logDone = true; Complete(); }
            if (_river != null && !_riverDone && _river.Crossed) { _riverDone = true; Complete(); }
            if (_bush != null && !_bushDone && _bush.Passed) { _bushDone = true; Complete(); }
        }

        void Complete() { if (_complete != null && _complete.clip != null) _complete.Play(); }

        // ------------------------------------------------------------------ per moment
        bool Done(Moment m, Vector3 feet)
        {
            var story = StoryManager.Instance;
            switch (m)
            {
                case Moment.Walk: return _introStation == null || Flat(feet, _introStation.position) > walkDoneDistance;
                case Moment.Mushrooms: return _pathShrooms == null || _pathShrooms.Highlighted == null || _pathShrooms.HighlightUsed;
                case Moment.Dandelion:
                    if (_dandelions == null) return true;
                    foreach (var d in _dandelions) if (d != null && (d.Blown || (d.item != null && d.item.WasEverGrabbed))) return true;
                    return false;
                case Moment.Log: return _log == null || _log.Crossed;
                case Moment.River: return _river == null || _river.Crossed;
                case Moment.Bush: return _bush == null || _bush.Passed;
                case Moment.Berries: return _berries == null || _berries.Eaten;
                case Moment.AdultBush: return _bush == null || _bush.Opened || feet.z < _bush.entranceZ - 0.3f;
                case Moment.AdultRiver: return _river == null || feet.z < _river.riverZ - _river.halfWidth;
                case Moment.AdultLog: return _log == null || feet.z < _log.logZ - _log.logRadius - 0.3f;
            }
            return true;
        }

        /// Flat distance from the feet to the object / obstacle of that moment (MaxValue = not here / not now).
        float Distance(Moment m, Vector3 feet)
        {
            float d = float.MaxValue;
            var story = StoryManager.Instance;
            switch (m)
            {
                case Moment.Walk:
                    if (_introStation == null || story == null || !story.Reached(StoryStep.Log)) break;
                    if (_walkReadyAt < 0f) _walkReadyAt = Time.time + walkHintDelay;
                    if (Time.time < _walkReadyAt) break;
                    d = Flat(feet, _introStation.position);
                    break;
                case Moment.Mushrooms:
                    // only the one highlighted mushroom (until it is first touched)
                    if (_pathShrooms == null || _pathShrooms.Highlighted == null || _pathShrooms.HighlightUsed) break;
                    d = Flat(feet, _pathShrooms.Highlighted.position);
                    break;
                case Moment.Dandelion:
                    if (_dandelions == null) break;
                    foreach (var dn in _dandelions)
                    {
                        if (dn == null || dn.head == null || dn.GetComponentInChildren<InteractOutline>() == null) continue; // only the highlighted one
                        d = Mathf.Min(d, Flat(feet, dn.head.position));
                    }
                    break;
                case Moment.Log:
                    if (_log == null || feet.z > _log.logZ) break;
                    d = Mathf.Max(0f, _log.logZ - _log.logRadius - feet.z);
                    break;
                case Moment.River:
                    if (_river == null || feet.z > _river.riverZ) break;
                    d = Mathf.Max(0f, _river.riverZ - _river.halfWidth - feet.z);
                    break;
                case Moment.Bush:
                    if (_bush == null || feet.z > _bush.exitZ) break;
                    d = Mathf.Max(0f, _bush.entranceZ - feet.z);
                    break;
                case Moment.Berries:
                    if (_berries == null || !_berries.Revealed || _berries.berries == null) break;
                    foreach (var b in _berries.berries)
                        if (b != null && !b.Locked && b.gameObject.activeInHierarchy) d = Mathf.Min(d, Flat(feet, b.transform.position));
                    break;
                case Moment.AdultBush:
                    if (_bush == null || feet.z < _bush.entranceZ) break;
                    d = Mathf.Max(0f, feet.z - _bush.exitZ);
                    break;
                case Moment.AdultRiver:
                    if (_river == null || feet.z < _river.riverZ) break;
                    d = Mathf.Max(0f, feet.z - (_river.riverZ + _river.halfWidth));
                    break;
                case Moment.AdultLog:
                    if (_log == null || feet.z < _log.logZ) break;
                    d = Mathf.Max(0f, feet.z - (_log.logZ + _log.logRadius));
                    break;
            }
            return d;
        }

        static Vector3 Feet(AgeController age)
        {
            var cc = age.character;
            if (cc != null) return cc.Pose.position + Vector3.down * (cc.Height * 0.5f);
            Vector3 h = age.Head.position; h.y = 0f; return h;
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ------------------------------------------------------------------ the card
        /// A world-space canvas under the eye camera (1 unit = 1 mm at adult size): a coloured frame, a dark
        /// background, the title (same colour as the frame) and the text. It grows with the text and is drawn
        /// over the world, so leaves or the log never cover it.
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
            _frame = go.AddComponent<Image>();
            _frame.color = frameColour; _frame.material = OnTop(4000); _frame.raycastTarget = false;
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
            _title = Label(bgGo.transform, "Title", font, 24f, frameColour, FontStyles.Bold);
            _title.characterSpacing = 12f;
            _body = Label(bgGo.transform, "Text", font, 32f, textColour, FontStyles.Normal);
            _body.textWrappingMode = TextWrappingModes.Normal;
            _body.richText = true;

            go.SetActive(false);
        }

        void Open(string cardTitle, string text, Color accent)
        {
            _title.text = cardTitle; _body.text = text;
            _frame.color = new Color(accent.r, accent.g, accent.b, 0.95f);
            _title.color = accent;
            _group.alpha = 0f; _shown = true; _shownAt = Time.time;
            _card.gameObject.SetActive(true);
            PinToCorner();
        }

        void Hide()
        {
            _shown = false;
            if (_card != null) _card.gameObject.SetActive(false);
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

        void LateUpdate()
        {
            if (_card != null && _card.gameObject.activeSelf) PinToCorner();
        }

        /// Puts the card's top-right corner in the top-right corner of what the player actually sees: the LEFT
        /// eye's frustum (its right edge is the narrow, nasal one, so both eyes see the card; it is also the eye
        /// the editor's Game view mirrors), limited to a window of "visibleAspect" (in the editor: the Game view).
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
            _card.localPosition = new Vector3(x, y, 1f) * cardDistance; // eye-anchor space (scaled with the body)
            _card.localRotation = Quaternion.identity; // flat to the screen, like a HUD: never tilts or swims
        }
    }
}
