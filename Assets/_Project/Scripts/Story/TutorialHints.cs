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
    ///  - YELLOW = mandatory tasks (log, river, bush, berries; the adult's river and log). The adult's bush has
    ///    no guidance at all (no hint, no glow).
    /// A hint pops up (with the "Pop Up" sound) when the player comes close to its object or obstacle, only
    /// once, and stays ~12 s; it goes as soon as the task is done, the player walks right up to the card (or past
    /// it), or walks well away. The log ("branch") hints only appear when the body touches the log. Each hint
    /// says exactly which Meta Quest controller button to use. A task's guiding
    /// glow (the rock at the log, the stepping stones, the adult's bridge logs) only lights up
    /// after its hint has appeared, and every glow goes out for good after the first interaction (grab,
    /// touch, step on it). The "Level Complete" sound plays once when the CHILD finishes a mandatory task
    /// (log, river, bush) - never for the adult. Falling into the river shows a warning.
    /// The child's words are playful and curious; the adult's are short and neutral.
    ///
    /// The card is FIXED IN THE WORLD: it appears in front of the player (a little to the right, at eye
    /// height, facing them) and stays exactly there - it doesn't follow the head, so it is calm and easy to
    /// read. It is drawn over everything. Story lines (mother, monologue, question) stay in the middle
    /// (Subtitles). EndingSequence uses ShowMessage().
    /// Controls (Meta Comprehensive Interaction Rig): left thumbstick = walk, right thumbstick = turn,
    /// A (right controller) = jump, grip button (side, middle finger) = grab, hold to carry, let go to drop.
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

        // the controller line under each hint (smaller, light grey; button names in white bold)
        const string Ctl = "\n<size=72%><color=#D8D8D8>";
        const string CtlEnd = "</color></size>";

        public Guide[] guides = Defaults();

        public static Guide[] Defaults() => new[]
        {
            // child: playful, curious
            new Guide { moment = Moment.Walk, kind = Kind.Mandatory, zoneRadius = 1.5f,
                text = "Let's go explore! Follow the path into the forest." + Ctl +
                       "<b><color=#FFFFFF>Walk:</color></b> push the LEFT thumbstick.\n" +
                       "<b><color=#FFFFFF>Turn:</color></b> push the RIGHT thumbstick left or right." + CtlEnd },
            new Guide { moment = Moment.Mushrooms, kind = Kind.Optional, zoneRadius = 1.2f,
                text = "Play around with your surroundings!" + Ctl +
                       "<b><color=#FFFFFF>Touch:</color></b> reach out and tap it with your hand (or just walk into it)." + CtlEnd },
            new Guide { moment = Moment.Dandelion, kind = Kind.Optional, zoneRadius = 1.5f,
                text = "Play around! Pick the dandelion and blow on it." + Ctl +
                       "<b><color=#FFFFFF>Pick:</color></b> reach it and HOLD the GRIP button (side of the controller, middle finger).\n" +
                       "<b><color=#FFFFFF>Blow:</color></b> keep holding and bring it close to your mouth." + CtlEnd },
            new Guide { moment = Moment.Log, kind = Kind.Mandatory, zoneRadius = 0.08f, // only when touching the log
                text = "The log is too high! Push the rock next to it and climb over." + Ctl +
                       "<b><color=#FFFFFF>Move the rock:</color></b> reach it, HOLD the GRIP button and drag it against the log. Let go of GRIP to leave it there.\n" +
                       "<b><color=#FFFFFF>Climb:</color></b> press A (right controller) to jump onto the rock, then A again to jump over the log." + CtlEnd },
            new Guide { moment = Moment.River, kind = Kind.Mandatory, zoneRadius = 2.2f,
                text = "Let's hop across the stones! Find them a bit to the right." + Ctl +
                       "<b><color=#FFFFFF>Jump:</color></b> walk with the LEFT thumbstick and press A (right controller) to hop from stone to stone." + CtlEnd },
            new Guide { moment = Moment.Bush, kind = Kind.Mandatory, zoneRadius = 3f,
                text = "What's hiding in there? Let's crawl through the tunnel!" + Ctl +
                       "<b><color=#FFFFFF>Crouch:</color></b> press down (click) the RIGHT thumbstick.\n" +
                       "<b><color=#FFFFFF>Crawl:</color></b> then push the LEFT thumbstick forward until you are out the other side." + CtlEnd },
            new Guide { moment = Moment.Berries, kind = Kind.Mandatory, zoneRadius = 1.6f,
                text = "Taste a magic berry!" + Ctl +
                       "<b><color=#FFFFFF>Pick:</color></b> reach a berry and HOLD the GRIP button.\n" +
                       "<b><color=#FFFFFF>Eat:</color></b> keep holding and bring it to your mouth." + CtlEnd },
            // adult: short, neutral, task-oriented
            // the adult's bush: no guidance at all (enabled = false)
            new Guide { moment = Moment.AdultBush, kind = Kind.Mandatory, zoneRadius = 2.2f, text = "Pass through the bush.", enabled = false },
            new Guide { moment = Moment.AdultRiver, kind = Kind.Mandatory, zoneRadius = 2f,
                text = "Cross the river. Build a bridge with the logs on the bank." + Ctl +
                       "<b><color=#FFFFFF>Carry:</color></b> reach a log and HOLD the GRIP button.\n" +
                       "<b><color=#FFFFFF>Place:</color></b> hold it over the river at the crossing and let go of GRIP. Three logs make the bridge." + CtlEnd },
            new Guide { moment = Moment.AdultLog, kind = Kind.Mandatory, zoneRadius = 0.08f, // only when touching the log
                text = "Step over the branch." + Ctl +
                       "<b><color=#FFFFFF>Jump:</color></b> walk up to it and press A (right controller)." + CtlEnd },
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
        [Tooltip("Seconds a hint stays up (enough to read it calmly).")]
        public float showSeconds = 12f;
        [Tooltip("A hint goes when the player walks this far (m) past its zone.")]
        public float walkAwayMargin = 3f;
        [Tooltip("Seconds a hint is guaranteed to stay readable: until then the card keeps keepDistance ahead of the " +
                 "player if they walk towards it.")]
        public float minReadSeconds = 3f;
        [Tooltip("During minReadSeconds the card never comes closer than this (world m).")]
        public float keepDistance = 1.3f;
        [Tooltip("After that the card stays fixed and goes once the eyes are this close to it (world m) - before the " +
                 "player reaches it, so they never walk into it.")]
        public float reachDistance = 1.0f;
        [Tooltip("Seconds after the intro before the walking hint.")]
        public float walkHintDelay = 1.5f;
        [Tooltip("Walking is done once the body is this far (m) from the start.")]
        public float walkDoneDistance = 1f;

        [Header("Card (fixed in the world, in front of the player)")]
        public string title = "HINT";
        public Color optionalColour = new Color(0.74f, 0.5f, 1f, 1f);
        public Color mandatoryColour = new Color(1f, 0.84f, 0.25f, 1f);
        [Tooltip("Distance of the card from the eyes when it appears (world metres, the same for the child and the " +
                 "adult). Its size grows with the distance, so it always looks the same size.")]
        public float cardDistance = 2.5f;
        [Tooltip("How far to the right of the view direction the card appears (degrees), so it doesn't cover the task.")]
        public float sideAngle = 14f;
        [Tooltip("Height of the card's centre relative to the eyes (m per metre of card distance).")]
        public float heightOffset = -0.04f;
        [Tooltip("Card width (m per metre of card distance).")]
        public float cardWidth = 0.5f;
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
        readonly List<GameObject> _adultLogGlow = new List<GameObject>();

        // ------------------------------------------------------------------ state
        RectTransform _card;
        CanvasGroup _group;
        Image _frame;
        TextMeshProUGUI _body, _title;
        AudioSource _pop, _complete;
        Guide _current;
        string _messageTitle, _message;
        bool _anchored; // a message pinned at a point in the world (the ending's choice over the teddy)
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

        /// Shows a message on the card pinned just above a point in the world (the teddy), facing the player and
        /// sized for its distance; it stays exactly there until ClearMessage() (works while the world is frozen).
        public void ShowMessageAt(string cardTitle, string text, Vector3 worldPoint, Color? accent = null)
        {
            _messageTitle = cardTitle; _message = text; _messageUntil = 0f;
            _current = null; _warning = false;
            if (_card == null) return;
            Open(cardTitle, text, accent ?? frameColour);
            var age = AgeController.Instance;
            if (age == null || age.Head == null) return;
            _anchored = true;
            Vector3 eye = age.Head.position;
            Vector3 face = worldPoint - eye; face.y = 0f;
            if (face.sqrMagnitude < 1e-4f) face = age.Head.forward;
            float dist = Mathf.Max(0.3f, Vector3.Distance(eye, worldPoint));
            _card.SetPositionAndRotation(worldPoint, Quaternion.LookRotation(face.normalized, Vector3.up));
            _card.localScale = Vector3.one * (0.001f * dist);
            _group.alpha = 1f;
        }

        public void ClearMessage()
        {
            _anchored = false;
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
                _group.alpha = Mathf.Min(1f, _group.alpha + Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeInSeconds));
            if (_message != null)
            {
                // a timed message (the teddy hint) also goes when reached; the ending's choice stays until answered
                if (_messageUntil > 0f && (Time.time > _messageUntil || CardReached())) ClearMessage();
                return;
            }

            var age = AgeController.Instance;
            var story = StoryManager.Instance;
            if (age == null || age.Head == null || story == null) return;
            bool child = age.CurrentAge == Age.Child && !age.IsTransitioning && !story.Is(StoryStep.Intro) && !story.Reached(StoryStep.GrowingUp);
            bool adult = age.CurrentAge == Age.Adult && !age.IsTransitioning && story.Is(StoryStep.AdultReturn);
            Vector3 feet = Feet(age);

            if (child) { StepOnStones(feet); LevelComplete(); }

            // the card that is up: goes after showSeconds, when its task is done, when the player walks right up to
            // it (or past it), or when the player walks away
            if (_shown && (_current != null || _warning))
            {
                bool gone = Time.time - _shownAt > showSeconds || (!child && !adult) || CardReached();
                if (_current != null && !gone)
                    gone = Done(_current.moment, feet) || Distance(_current.moment, feet) > _current.zoneRadius + walkAwayMargin;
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
                case Moment.Log: // the gap between the body and the log (0 = touching it)
                    if (_log == null || feet.z > _log.logZ) break;
                    d = Mathf.Max(0f, _log.logZ - _log.logRadius - feet.z - BodyRadius());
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
                case Moment.AdultLog: // the gap between the body and the log (0 = touching it)
                    if (_log == null || feet.z < _log.logZ) break;
                    d = Mathf.Max(0f, feet.z - (_log.logZ + _log.logRadius) - BodyRadius());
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

        static float BodyRadius()
        {
            var age = AgeController.Instance;
            return age != null && age.character != null ? age.character.Radius : 0f;
        }

        /// How far ahead of the eyes the card is (along its facing; negative = walked past it).
        float CardAhead()
        {
            var age = AgeController.Instance;
            if (_card == null || !_card.gameObject.activeSelf || age == null || age.Head == null) return float.MaxValue;
            return Vector3.Dot(_card.position - age.Head.position, _card.forward);
        }

        /// The player has come close to the card (after it had time to be read): it goes before they reach it.
        bool CardReached() => Time.time - _shownAt >= minReadSeconds && CardAhead() < reachDistance;

        void LateUpdate()
        {
            // while the hint is new, the card backs away from a player walking towards it, so it can be read
            if (_card == null || !_card.gameObject.activeSelf || _anchored || Time.time - _shownAt >= minReadSeconds) return;
            float ahead = CardAhead();
            if (ahead < keepDistance) _card.position += _card.forward * (keepDistance - ahead);
        }

        // ------------------------------------------------------------------ the card
        /// A world-space canvas (1 unit = 1 mm at adult size): a coloured frame, a dark background, the title
        /// (same colour as the frame) and the text. It grows with the text and is drawn over the world, so
        /// leaves or the log never cover it. It is placed once when it opens and then stays put.
        void BuildCard()
        {
            var age = AgeController.Instance;
            Transform eye = age != null ? age.Head : null;
            if (eye == null) { Debug.LogWarning("[TutorialHints] No eye camera found."); return; }

            var go = new GameObject("TutorialHintCard", typeof(RectTransform)); // scene root: fixed in the world
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            _group = go.AddComponent<CanvasGroup>();
            _group.interactable = false; _group.blocksRaycasts = false;
            _card = (RectTransform)go.transform;
            _card.pivot = new Vector2(0.5f, 0.5f);
            _card.sizeDelta = new Vector2(cardWidth * 1000f, 100f);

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
            PlaceInFront();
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

        /// Puts the card in front of the player (a little to the right, around eye height, facing them) and
        /// leaves it there: it is fixed in the world, it never follows the head. It is cardDistance metres away
        /// for both ages and sized with that distance, so it always looks the same size.
        void PlaceInFront()
        {
            var age = AgeController.Instance;
            Transform eye = age != null ? age.Head : null;
            if (_card == null || eye == null) return;
            float scale = Mathf.Max(0.05f, cardDistance); // 1 mm per unit at 1 m: same look at any distance
            Vector3 fwd = eye.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) { fwd = eye.up; fwd.y = 0f; }
            fwd = Quaternion.Euler(0f, sideAngle, 0f) * fwd.normalized;
            Vector3 pos = eye.position + fwd * cardDistance + Vector3.up * (heightOffset * scale);
            _card.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, Vector3.up)); // upright, faces the player
            _card.localScale = Vector3.one * (0.001f * scale);
        }
    }
}
