using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using VContainer;

namespace Game.Market.Unity
{
    /// <summary>
    /// Runs the market session: Title → Entering → Explore with its modal states, routes input,
    /// applies the stamp, find and favourite rules, and owns the world, HUD and overlays.
    /// </summary>
    public sealed partial class MarketDirector : MonoBehaviour, IMarketHost
    {
        public enum State { Title, Entering, Explore, Sitting, Dialogue, Travel }

        [SerializeField] Camera worldCamera;

        MarketArt art;
        MarketCatalog catalog;
        MarketLayout layout;
        MarketProgress progress;
        PlayerOptions options;
        MarketAudio audioMix;
        readonly UiMetrics metrics = new UiMetrics();
        readonly MarketClock clock = new MarketClock();
        MarketWorld world;
        CameraRig rig;

        RectTransform canvasRt, overlayLayer;
        HudView hud;
        ToastStack toasts;
        WorldPrompt prompt;
        HintPlate hints;
        DialogueBox dialogue;
        TouchControls touch;
        StreetInput street;
        TitleCardView title;
        RotatePromptView rotate;
        RectTransform hudRoot, ring;
        Image ringImg;
        readonly Dictionary<OverlayId, Overlay> overlays = new Dictionary<OverlayId, Overlay>();
        readonly List<(Overlay overlay, bool returnHere)> stack = new List<(Overlay, bool)>();

        InputAction move, interact, escape, backspace, pauseKey, mapKey, passportKey, anyKey, orderKey;
        public State Current { get; private set; }
        bool touchMode, keysSeen;
        float lastTouchTime = -10f;
        bool moveLocked;
        float inputLockUntil;
        bool escQueued;
        Vector2Int navDir;
        float navHeld, navRepeat;
        Interactable focus, pendingInteract;
        Interactable sitBench;
        int pendingFind;
        string pendingFindLabel;
        Sprite pendingFindIcon;
        Vector3 pendingFindPos;
        bool walkHintDone, interactHintDone;
        float walkMoved, interactHintAge;
        bool started;
        int lastW, lastH;
        bool focusLost;

        [Inject]
        public void Construct(MarketArt a, MarketCatalog c, MarketLayout l, MarketProgress p, PlayerOptions o)
        {
            art = a;
            catalog = c;
            layout = l;
            progress = p;
            options = o;
        }

        // ---------- IMarketHost ----------
        public MarketArt Art => art;
        public MarketCatalog Catalog => catalog;
        public MarketLayout Layout => world != null ? world.Layout : layout;
        public MarketProgress Progress => progress;
        public PlayerOptions Options => options;
        public MarketAudio Audio => audioMix;
        public UiMetrics Metrics => metrics;
        public bool TouchMode => touchMode;
        public bool HeadsetPointer => inVr || (!touchMode && !keysSeen && BrowserDevice.IsHeadset);
        public Vector2 PlayerPosition => world != null ? world.Player.Feet : Vector2.zero;
        public Texture MapTexture => world != null ? world.MapTexture : null;
        public MarketWorld World => world;
        public Interactable Focused => focus;
        public IReadOnlyList<(Overlay overlay, bool returnHere)> OverlayStack => stack;
        public DialogueBox Dialogue => dialogue;
        public HudView Hud => hud;
        public TouchControls Touch => touch;
        public CameraRig Rig => rig;

        void Start()
        {
            Ui.Art = art;
            Application.targetFrameRate = 60;
            BuildInput();
            UpdateMetrics();

            audioMix = new GameObject("Audio").AddComponent<MarketAudio>();
            audioMix.transform.SetParent(transform, false);
            audioMix.Init(art, options);

            rig = worldCamera.gameObject.AddComponent<CameraRig>();
            rig.Init(worldCamera);
            rig.Snap(layout.Spawn);

            world = BuildDistrict(0);
            rig.SetStorefronts(world.StorefrontViews);
            audioMix.SetKitchens(world.Kitchens);

            BuildUi();
            VrSetup();
            BeginTitle();
            started = true;
        }

        void OnDestroy()
        {
            foreach (var a in new[] { move, interact, escape, backspace, pauseKey, mapKey, passportKey, anyKey, orderKey }) a?.Dispose();
            progress.Changed -= OnProgressChanged;
        }

        void BuildInput()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            interact = new InputAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Keyboard>/space");
            interact.AddBinding("<Keyboard>/enter");
            interact.AddBinding("<Keyboard>/numpadEnter");
            escape = new InputAction("Escape", InputActionType.Button, "<Keyboard>/escape");
            backspace = new InputAction("Backspace", InputActionType.Button, "<Keyboard>/backspace");
            pauseKey = new InputAction("Pause", InputActionType.Button, "<Keyboard>/p");
            mapKey = new InputAction("Map", InputActionType.Button, "<Keyboard>/m");
            passportKey = new InputAction("Passport", InputActionType.Button, "<Keyboard>/tab");
            anyKey = new InputAction("AnyKey", InputActionType.Button, "<Keyboard>/anyKey");
            orderKey = new InputAction("OrderTray", InputActionType.Button, "<Keyboard>/o");
            foreach (var a in new[] { move, interact, escape, backspace, pauseKey, mapKey, passportKey, anyKey, orderKey }) a.Enable();
        }

        void BuildUi()
        {
            var go = new GameObject("MarketCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            scaler.referencePixelsPerUnit = 100;
            go.AddComponent<GraphicRaycaster>();
            canvasRt = (RectTransform)go.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            // Back to front: street catcher, world prompt, HUD, touch, hints, dialogue, overlays, toasts, title, rotate.
            var streetRt = Ui.Rect("Street", canvasRt).Fill();
            var catcher = streetRt.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;
            street = streetRt.gameObject.AddComponent<StreetInput>();
            street.Tapped = OnStreetTap;
            street.TouchSeen = OnTouchSeen;
            street.MouseSeen = OnMouseSeen;
            street.CanWalk = street.CanLook = CanChangeView;
            street.Turned = delta => RotateView(delta.x * 180f, -delta.y * 115f);
            street.Zoomed = ZoomView;

            ring = Ui.Image(canvasRt, art.Ui("touch/press_halo"), "Ring").rectTransform;
            ring.anchorMin = ring.anchorMax = Vector2.zero;
            ring.sizeDelta = new Vector2(48, 48);
            ringImg = ring.GetComponent<Image>();
            ring.gameObject.SetActive(false);

            prompt = new GameObject("WorldPrompt").AddComponent<WorldPrompt>();
            prompt.transform.SetParent(transform, false);
            prompt.Build(this, Ui.Rect("PromptLayer", canvasRt).Fill());

            hudRoot = Ui.Rect("Hud", canvasRt).Fill();
            hud = hudRoot.gameObject.AddComponent<HudView>();
            hud.Build(this, hudRoot);
            hud.PauseClicked = () => { if (CanPause()) OpenPause(); };
            hud.MapClicked = () => { StandIfSitting(); Open(OverlayId.Map); };
            hud.PassportClicked = () => { StandIfSitting(); Open(OverlayId.Passport); };
            hud.TastingClicked = () => { StandIfSitting(); Open(OverlayId.Tasting); };
            hud.TrayClicked = () => { StandIfSitting(); Open(OverlayId.OrderTray); };

            var touchRoot = Ui.Rect("TouchLayer", canvasRt).Fill();
            touch = touchRoot.gameObject.AddComponent<TouchControls>();
            touch.Build(this, touchRoot);
            touch.ActionPressed = OnActionButton;
            street.Touch = touch;

            var hintRoot = Ui.Rect("Hints", canvasRt).Fill();
            hints = hintRoot.gameObject.AddComponent<HintPlate>();
            hints.Build(this, hintRoot);

            dialogue = new GameObject("Dialogue").AddComponent<DialogueBox>();
            dialogue.transform.SetParent(transform, false);
            dialogue.Build(this, Ui.Rect("DialogueLayer", canvasRt).Fill());
            dialogue.HookClicks();
            dialogue.Finished = OnDialogueFinished;

            // Toasts sit under the overlay scrim (GDD layering); the ones raised inside an overlay wait or drop.
            var toastRoot = Ui.Rect("Toasts", canvasRt).Fill();
            toasts = toastRoot.gameObject.AddComponent<ToastStack>();
            toasts.Build(this, toastRoot);

            overlayLayer = Ui.Rect("Overlays", canvasRt).Fill();
            AddOverlay<MenuOverlay>(OverlayId.Menu);
            AddOverlay<TastingOverlay>(OverlayId.Tasting);
            AddOverlay<PassportOverlay>(OverlayId.Passport);
            AddOverlay<MapOverlay>(OverlayId.Map);
            AddOverlay<KioskOverlay>(OverlayId.Kiosk);
            AddOverlay<FinaleOverlay>(OverlayId.Finale);
            AddOverlay<DistrictFinaleOverlay>(OverlayId.DistrictFinale);
            AddOverlay<ArPortalOverlay>(OverlayId.ArPortal);
            AddOverlay<OrderTrayOverlay>(OverlayId.OrderTray);
            AddOverlay<OrderPortalOverlay>(OverlayId.OrderPortal);
            AddOverlay<MarketCodeOverlay>(OverlayId.MarketCode);
            AddOverlay<CodeEntryOverlay>(OverlayId.CodeEntry);
            AddOverlay<PauseOverlay>(OverlayId.Pause);

            var titleRoot = Ui.Rect("Title", canvasRt).Fill();
            title = titleRoot.gameObject.AddComponent<TitleCardView>();
            title.Build(this, titleRoot);
            var titleClick = titleRoot.GetComponent<Image>();
            if (titleClick == null)
            {
                titleClick = titleRoot.gameObject.AddComponent<Image>();
                titleClick.color = Color.clear;
            }
            titleClick.raycastTarget = true;
            var relay = titleRoot.gameObject.AddComponent<TitlePressRelay>();
            relay.Pressed = e => { if (e) OnTouchSeen(); else OnMouseSeen(); if (Current == State.Title) ArmTitle(); };
            title.StartPressed = () => { ArmTitle(); BeginNewMarket(); };
            title.ContinuePressed = () => { ArmTitle(); OpenCodeEntry(); };
            title.VrPressed = () => { ArmTitle(); ToggleVr(); };

            // Travel: the night-ink fade and the district title card over it.
            fade = Ui.Solid(canvasRt, Palette.Night, "TravelFade");
            fade.rectTransform.Fill();
            fade.raycastTarget = false;
            fade.canvasRenderer.SetAlpha(0);
            fade.gameObject.SetActive(false);
            var cardRoot = Ui.Rect("DistrictCard", canvasRt).Fill();
            card = cardRoot.gameObject.AddComponent<DistrictCardView>();
            card.Build(this, cardRoot);

            var rotateRoot = Ui.Rect("Rotate", canvasRt).Fill();
            rotate = rotateRoot.gameObject.AddComponent<RotatePromptView>();
            rotate.Build(this, rotateRoot);

            progress.Changed += OnProgressChanged;
        }

        void AddOverlay<T>(OverlayId id) where T : Overlay
        {
            var rt = Ui.Rect(id.ToString(), overlayLayer).Fill();
            var o = rt.gameObject.AddComponent<T>();
            o.Setup(this, rt);
            overlays[id] = o;
        }

        public T Get<T>(OverlayId id) where T : Overlay => overlays[id] as T;

        void OnProgressChanged() { }

        // ---------- session flow ----------

        // ---------- districts ----------

        readonly MarketWorld[] worlds = new MarketWorld[3];
        int districtIndex;
        Image fade;
        DistrictCardView card;

        MarketWorld BuildDistrict(int i)
        {
            if (worlds[i] != null) return worlds[i];
            var lay = LayoutOf(MarketDistricts.Ids[i]);
            var w = new GameObject("World " + MarketDistricts.Names[i]).AddComponent<MarketWorld>();
            w.transform.SetParent(transform, false);
            w.Build(art, lay, catalog, clock, audioMix, BrowserDevice.LowPower);
            w.Player.SetOutfit(progress.Coat, progress.Hat);
            w.Player.ArrivedAtDestination = OnArrived;
            if (inVr) { w.Player.SetHidden(true); w.SetSkyline(true); }
            worlds[i] = w;
            return w;
        }

        /// <summary>Shows a district (built on first visit), places the player and snaps the camera.</summary>
        void SwitchDistrict(int i, Vector2 at, Vector2 facing, bool crossfade)
        {
            var next = BuildDistrict(i);
            for (var k = 0; k < worlds.Length; k++) if (worlds[k] != null) worlds[k].gameObject.SetActive(k == i);
            world = next;
            districtIndex = i;
            districtId = MarketDistricts.Ids[i];
            world.Player.SetOutfit(progress.Coat, progress.Hat);
            world.Player.Teleport(at);
            world.Player.Face(facing);
            rig.SetStorefronts(world.StorefrontViews);
            rig.Snap(at);
            audioMix.SetDistrict(i, crossfade);
            audioMix.SetKitchens(world.Kitchens);
            if (hud != null) hud.SetDistrict();
            ClearHolograms();
            focus = null;
            pendingInteract = null;
        }

        readonly MarketLayout[] layouts = new MarketLayout[3];
        readonly Texture[] maps = new Texture[3];

        public MarketLayout LayoutOf(string district)
        {
            var i = Mathf.Max(0, MarketDistricts.IndexOf(district));
            if (worlds[i] != null) return worlds[i].Layout;
            return layouts[i] ?? (layouts[i] = i == 0 ? layout : MarketLayout.Parse(art.Json(MarketDistricts.Fixtures[i])));
        }

        public Texture MapOf(string district)
        {
            var i = Mathf.Max(0, MarketDistricts.IndexOf(district));
            if (worlds[i] != null) return worlds[i].MapTexture;
            return maps[i] ?? (maps[i] = MarketWorld.MakeMapTexture(LayoutOf(district)));
        }

        LayoutExit travelExit;
        float travelT;
        bool travelSwitched, travelFocusLost;

        void CheckExits()
        {
            if (Current != State.Explore || Top != null) return;
            var feet = world.Player.Feet;
            foreach (var e in world.Layout.Exits)
                if (e.Rect.Contains(feet)) { StartTravel(e); return; }
        }

        void StartTravel(LayoutExit exit)
        {
            Current = State.Travel;
            travelExit = exit;
            travelT = 0;
            travelSwitched = false;
            world.Player.ClearDestination();
            pendingInteract = null;
            street.Release();
            touch.EndStick();
            hints.Show(HintPlate.Kind.None);
            escQueued = false;
            audioMix.Play("sfx-district-travel");
            fade.gameObject.SetActive(true);
            fade.transform.SetAsLastSibling();
            card.transform.SetAsLastSibling();
            rotate.transform.SetAsLastSibling();
        }

        void TickTravel(float dt)
        {
            if (Current != State.Travel) return;
            travelT += dt;
            if (travelT < 0.2f) { fade.canvasRenderer.SetAlpha(travelT / 0.2f); return; }
            if (!travelSwitched)
            {
                travelSwitched = true;
                fade.canvasRenderer.SetAlpha(1);
                var to = MarketDistricts.IndexOf(travelExit.To);
                card.Show(to);
                var dest = LayoutOf(travelExit.To);
                SwitchDistrict(to, dest.TileToWorld(travelExit.ArriveTile.x, travelExit.ArriveTile.y), travelExit.Facing, true);
            }
            if (travelT < 1.4f) return;
            card.Hide();
            if (travelT < 1.6f) { fade.canvasRenderer.SetAlpha(1f - (travelT - 1.4f) / 0.2f); return; }
            fade.canvasRenderer.SetAlpha(0);
            fade.gameObject.SetActive(false);
            Current = State.Explore;
            moveLocked = true;
            if (districtIndex == 1 && !progress.VisitedSteps)
            {
                progress.VisitedSteps = true;
                Toast("New district: Lantern Steps", art.Icon("signpost"), Palette.Ink);
            }
            else if (districtIndex == 2 && !progress.VisitedPier)
            {
                progress.VisitedPier = true;
                Toast("New district: Fogline Pier", art.Icon("signpost"), Palette.Ink);
            }
            if (travelFocusLost)
            {
                travelFocusLost = false;
                OpenPause();
            }
        }

        // ---------- order holograms ----------

        OrderTicket pendingOrder;
        float orderTimer = -1f;
        OrderHolograms holograms;

        void TickOrder()
        {
            if (orderTimer <= 0) return;
            orderTimer -= clock.Dt; // world time: stops while Pause is open
            if (orderTimer > 0) return;
            audioMix.Play("sfx-order-ready");
            audioMix.OrderDuck(1.6f);
            var text = "Your order is ready at the portal table";
            if (Top != null) deferred.Add((text, art.Icon("bell"), Palette.Ink, false));
            else Toast(text, art.Icon("bell"), Palette.Ink);
            ClearHolograms();
            if (world.HologramAnchor == Vector3.zero || pendingOrder == null) return;
            var dishes = new List<DishRecord>();
            foreach (var (dish, _) in pendingOrder.Lines) if (dishes.Count < 3) dishes.Add(dish);
            holograms = OrderHolograms.Create(world.FxRoot, world.HologramAnchor, dishes, Models, clock, art);
        }

        void ClearHolograms()
        {
            if (holograms != null) Destroy(holograms.gameObject);
            holograms = null;
        }

        bool titleArmed;

        /// <summary>The first key, click or tap on the title starts the audio and focuses Start.</summary>
        void ArmTitle()
        {
            if (titleArmed) return;
            titleArmed = true;
            if (!audioMix.Started) audioMix.StartBeds();
        }

        void BeginTitle()
        {
            Current = State.Title;
            titleArmed = audioMix != null && audioMix.Started;
            world.Player.Teleport(layout.Spawn);
            world.Player.SetOutfit(progress.Coat, progress.Hat);
            rig.ResetView();
            rig.Snap(layout.Spawn + new Vector2(0, 2f));
            title.gameObject.SetActive(true);
            title.Show();
            walkHintDone = interactHintDone = false;
            lookHintDone = false;
            walkMoved = 0;
            hints.Show(HintPlate.Kind.None);
            hints.SetSitting(false);
        }

        void EnterMarket()
        {
            if (!audioMix.Started) audioMix.StartBeds();
            audioMix.Ui("sfx-ui-select");
            world.Player.SetOutfit(progress.Coat, progress.Hat);
            title.Hide();
            Current = State.Entering;
            moveLocked = true;
            if (inVr)
            {
                // In a headset the walk in is a blink through the gate rather than an automatic stroll.
                VrBlink(() => { world.Player.Teleport(layout.EntryWalkTo); OnArrived(); });
                return;
            }
            world.Player.SetDestination(new List<Vector2> { layout.Spawn, layout.EntryWalkTo });
        }

        void OnArrived()
        {
            if (Current == State.Entering)
            {
                world.Player.transform.position = layout.EntryWalkTo;
                Current = State.Explore;
                if (!walkHintDone) hints.Show(HintPlate.Kind.Walk);
                if (welcomeBack)
                {
                    welcomeBack = false;
                    Toast("Welcome back!", art.Icon("code"), Palette.Ink);
                }
                return;
            }
            if (pendingInteract != null)
            {
                var target = pendingInteract;
                pendingInteract = null;
                UpdateFocus();
                if (focus == target) Interact(target);
            }
        }

        public void RestartMarket()
        {
            progress.Reset();
            tray.Clear();
            orderTimer = -1f;
            pendingOrder = null;
            welcomeBack = false;
            CloseAllOverlays();
            if (Current == State.Travel) { fade.gameObject.SetActive(false); card.Hide(); }
            SwitchDistrict(0, layout.Spawn, Vector2.up, false);
            if (dialogue.IsOpen) dialogue.Close();
            pendingFind = 0;
            deferred.Clear();
            finaleAt = -1f;
            toasts.ClearAll();
            foreach (var w in worlds) if (w != null) w.ResetWorld();
            clock.Paused = false;
            audioMix.PauseDuckDb = 0;
            audioMix.SitMusicDuckDb = audioMix.SitRainBoostDb = 0;
            sitBench = null;
            BeginTitle();
        }

        // ---------- frame ----------

        void Update()
        {
            if (!started) return;
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            UpdateMetrics();
            clock.ReducedMotion = options.ReducedMotion;
            UiSettings.ReducedMotion = options.ReducedMotion;
            var portrait = UiScreen.Height > UiScreen.Width;
            rotate.SetVisible(portrait);
            var top = Top;
            clock.Paused = (top != null && top is PauseOverlay) || portrait;
            audioMix.PauseDuckDb = top is PauseOverlay ? -6f : 0f;
            clock.Advance(dt);
            audioMix.PortalOpen = top is ArPortalOverlay;

            DetectDevices();
            VrFrame(dt);
            if (!portrait) HandleInput(dt);
            else street.Release();
            if (CanChangeView()) HandleViewKeys(dt);
            TickTravel(dt);
            TickOrder();

            // Player
            var allowMove = Current == State.Explore || Current == State.Entering;
            var input = Vector2.zero;
            if (Current == State.Explore && top == null)
            {
                input = moveLocked ? Vector2.zero : move.ReadValue<Vector2>();
                if (touch.StickHeld) input = touch.Value;
                if (inVr && vrMove.sqrMagnitude > 0.0001f) input = vrMove;
                input = rig.ToStreetDirection(input);
                var preview = PreviewInput(dt);
                if (preview != Vector2.zero) input = preview;
                if (input.sqrMagnitude > 0.0001f && world.Player.HasDestination) { world.Player.ClearDestination(); pendingInteract = null; }
            }
            if (inVr && Current == State.Explore && top == null && !clock.Paused) world.Player.Nudge(xr.RoomStep);
            world.Player.Tick(input, clock.Paused ? 0f : dt, allowMove && top == null);
            if (Current == State.Explore && world.Player.Moving && hints.Showing == HintPlate.Kind.Walk)
            {
                walkMoved += dt;
                if (walkMoved >= 0.8f) { walkHintDone = true; hints.Hide(); }
            }
            if (hints.Showing == HintPlate.Kind.Walk && hints.ShownFor > 15f) { walkHintDone = true; hints.Hide(); }
            if (hints.Showing == HintPlate.Kind.Interact)
            {
                interactHintAge += dt;
                // It goes after 6 s, or soon once nothing is in reach any more.
                if (interactHintAge > 6f || (focus == null && interactHintAge > 1.5f)) { interactHintDone = true; hints.Hide(); }
            }

            TickLookHint();
            if (inVr) VrPlace(dt);
            else rig.Follow(world.Player.Feet, world.Player.Moving ? world.Player.Facing : Vector2.zero,
                options.ReducedMotion, clock.Paused ? 0f : dt);
            world.PresentActors(rig);
            CheckExits();
            UpdateFocus();
            UpdateAmbience();

            // UI
            var exploreUi = (Current == State.Explore || Current == State.Sitting) && top == null;
            Ui.SetActive(hudRoot, exploreUi);
            touch.SetVisible(touchMode && (exploreUi || Current == State.Entering) && !dialogue.IsOpen && Current != State.Travel);
            touch.ShowGhost = hints.Showing == HintPlate.Kind.Walk;
            touch.CanInteract = focus != null && exploreUi && Current == State.Explore;
            touch.Tick();
            hud.Tick();
            toasts.MaxWidth = top != null ? Mathf.Min(640, metrics.PanelWidth() * 0.42f) : Mathf.Min(880, 2 * (hud.MinimapLeft - 32 - metrics.W / 2));
            FlushDeferredToasts();
            if (finaleAt > 0 && Time.unscaledTime >= finaleAt)
            {
                finaleAt = -1f;
                CheckFinale();
            }
            toasts.AtBottom = top != null;
            toasts.Tick(dt);
            prompt.Set(Current == State.Explore && top == null ? focus : null);
            prompt.Tick(rig, dt, toasts.Bottom);
            hints.Hidden = Top != null || Current == State.Dialogue || Current == State.Travel || portrait;
            hints.Tick(dt);
            dialogue.Tick(dt);
            foreach (var o in overlays.Values) if (o.IsOpen) o.Tick(dt);
            TickRing(dt);
            TickFinaleLanterns(dt);
            vrAct = vrBack = false;
        }

        void UpdateMetrics()
        {
            var w = UiScreen.Width;
            var h = Mathf.Max(1, UiScreen.Height);
            var k = 1080f / h;
            metrics.H = 1080;
            metrics.W = w * k;
            metrics.Touch = touchMode;
            var safe = UiScreen.SafeArea;
            float Edge(float px, float extra) => px > 0.5f ? Mathf.Max(48, px * k + extra) : 48;
            metrics.SafeL = Edge(safe.xMin, 24);
            metrics.SafeR = Edge(w - safe.xMax, 24);
            metrics.SafeT = Edge(h - safe.yMax, 24);
            metrics.SafeB = Edge(safe.yMin, 24);
            if (w != lastW || h != lastH)
            {
                lastW = w;
                lastH = h;
                if (hud != null) Relayout();
            }
        }

        void Relayout()
        {
            hud.Relayout();
            touch.Relayout();
            dialogue.Relayout();
            title.Relayout();
            card.Relayout();
            foreach (var o in overlays.Values) if (o.IsOpen) o.Relayout();
            Invoke(nameof(DirtyText), 0.05f);
        }

        void DirtyText()
        {
            foreach (var t in canvasRt.GetComponentsInChildren<TMPro.TMP_Text>(true)) t.SetAllDirty();
        }

        void DetectDevices()
        {
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) OnTouchSeen();
            if (anyKey.WasPressedThisFrame() || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame))
            {
                keysSeen = true;
                SetTouchMode(false);
            }
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) OnMouseSeen();
        }

        void OnTouchSeen()
        {
            lastTouchTime = Time.unscaledTime;
            SetTouchMode(true);
        }

        void OnMouseSeen()
        {
            if (Time.unscaledTime - lastTouchTime < 0.6f) return;
            SetTouchMode(false);
        }

        void SetTouchMode(bool on)
        {
            if (touchMode == on) return;
            touchMode = on;
            metrics.Touch = on;
            foreach (var o in overlays.Values) o.Focus.ShowRing = !on;
            foreach (var o in overlays.Values) o.Focus.RefreshRing();
            dialogue.Relayout();
        }

        Overlay Top => stack.Count > 0 ? stack[stack.Count - 1].overlay : null;

        // ---------- input ----------

        void HandleInput(float dt)
        {
            var esc = escape.WasPressedThisFrame() || vrBack;
            var back = esc || backspace.WasPressedThisFrame();
            var act = interact.WasPressedThisFrame() || (vrAct && Top == null);
            var p = pauseKey.WasPressedThisFrame();
            var m = mapKey.WasPressedThisFrame();
            var tab = passportKey.WasPressedThisFrame();
            var mv = move.ReadValue<Vector2>();
            if (moveLocked && mv.sqrMagnitude < 0.01f) moveLocked = false;

            if (Time.unscaledTime < inputLockUntil)
            {
                if (esc) escQueued = true;
                return;
            }
            if (escQueued) { esc = back = true; escQueued = false; }

            var top = Top;
            if (Current == State.Travel) return;
            var o = orderKey.WasPressedThisFrame();
            if (top is CodeEntryOverlay)
            {
                // Typing has priority over every game key; only Esc leaves (to the title).
                if (esc && !top.Back()) CloseTop();
                return;
            }
            if (top != null)
            {
                if (back)
                {
                    if (top is PauseOverlay && !esc) { }
                    else if (!top.Back()) CloseTop();
                    return;
                }
                if (p && top is PauseOverlay) { if (!top.Back()) CloseTop(); return; }
                if ((m || tab) && !(top is PauseOverlay) && !(top is FinaleOverlay) && !(top is DistrictFinaleOverlay)
                    && !(top is ArPortalOverlay) && !(top is MarketCodeOverlay))
                {
                    var want = m ? OverlayId.Map : OverlayId.Passport;
                    if (overlays[want] == top) CloseTop();
                    else Open(want);
                    return;
                }
                if (act) { top.Submit(); return; }
                NavRepeat(top, mv, dt);
                return;
            }

            switch (Current)
            {
                case State.Title:
                    if (!titleArmed) { if (anyKey.WasPressedThisFrame()) ArmTitle(); break; }
                    if (act) title.Submit();
                    else if (Mathf.Abs(mv.x) > 0.5f && navDir.x != (mv.x > 0 ? 1 : -1)) title.Navigate(mv.x > 0 ? 1 : -1);
                    navDir = new Vector2Int(Mathf.Abs(mv.x) > 0.5f ? (mv.x > 0 ? 1 : -1) : 0, 0);
                    break;
                case State.Entering:
                    if (esc || p) OpenPause();
                    break;
                case State.Dialogue:
                    if (act) dialogue.Advance();
                    else if (back) dialogue.Close();
                    break;
                case State.Sitting:
                    if (esc || p) { OpenPause(); break; }
                    if (m || tab || o) { StandIfSitting(); Open(m ? OverlayId.Map : tab ? OverlayId.Passport : OverlayId.OrderTray); break; }
                    if (act || (!moveLocked && mv.sqrMagnitude > 0.01f) || touch.StickHeld) { StandIfSitting(); moveLocked = act || moveLocked; }
                    break;
                case State.Explore:
                    if (esc || p) { OpenPause(); break; }
                    if (m) { Open(OverlayId.Map); break; }
                    if (tab) { Open(OverlayId.Passport); break; }
                    if (o) { Open(OverlayId.OrderTray); break; }
                    if (act && focus != null) Interact(focus);
                    break;
            }
        }

        void NavRepeat(Overlay top, Vector2 mv, float dt)
        {
            var dir = Vector2Int.zero;
            if (!moveLocked)
            {
                if (Mathf.Abs(mv.x) > 0.5f) dir.x = mv.x > 0 ? 1 : -1;
                else if (Mathf.Abs(mv.y) > 0.5f) dir.y = mv.y > 0 ? 1 : -1;
            }
            if (dir == Vector2Int.zero) { navDir = dir; return; }
            if (dir != navDir)
            {
                navDir = dir;
                navHeld = 0;
                navRepeat = 0.4f;
                top.Navigate(dir);
                return;
            }
            navHeld += dt;
            if (navHeld >= navRepeat)
            {
                navRepeat += 0.18f;
                top.Navigate(dir);
            }
        }

        void OnActionButton()
        {
            OnTouchSeen();
            if (Current == State.Explore && Top == null && focus != null) Interact(focus);
            else if (Current == State.Sitting) StandIfSitting();
        }

        void OnStreetTap(Vector2 screen)
        {
            if (Top != null) return;
            if (Current == State.Title) { ArmTitle(); return; }
            if (Current == State.Sitting) { StandIfSitting(); return; }
            if (Current != State.Explore) return;
            var ray = rig.ScreenRay(screen);
            var target = RayTarget(ray, out var onStreet, out var wp, out var streetDistance, out var block);
            if (target != null)
            {
                var goal = ApproachPoint(target);
                var path = world.Paths.Find(world.Player.Feet, goal, true);
                if (path != null)
                {
                    pendingInteract = target;
                    world.Player.SetDestination(path);
                    ShowRing(goal, true);
                    return;
                }
            }
            if (!onStreet) return;
            var route = block >= streetDistance && world.IsStreet(wp) ? world.Paths.Find(world.Player.Feet, wp) : null;
            if (route == null)
            {
                audioMix.Play("sfx-bump", 1f, 0f, true);
                ShowRing(block < streetDistance ? (Vector2)ray.GetPoint(block) : wp, false);
                return;
            }
            pendingInteract = null;
            world.Player.SetDestination(route);
            ShowRing(wp, true);
        }

        /// <summary>What a ray from the eye or a controller points at: the nearest thing to use, and where it meets the street.</summary>
        Interactable RayTarget(Ray ray, out bool onStreet, out Vector2 wp, out float streetDistance, out float block)
        {
            onStreet = rig.TryStreetPoint(ray, out wp, out streetDistance);
            block = rig.FirstBlockOnRay(world, ray, onStreet ? streetDistance : rig.Cam.farClipPlane);
            var nearest = Mathf.Min(block, onStreet ? streetDistance + 0.08f : rig.Cam.farClipPlane);
            Interactable target = null;
            foreach (var it in world.Interactables)
            {
                if (!it.Available() && it.Kind != InteractKind.Puddle) continue;
                if (it.Kind == InteractKind.Puddle && progress.HasFind(it.Id)) continue;
                if (it.Kind == InteractKind.Gate && world.GateFaded) continue;
                var hits = it.TryHitBy(ray, out var at);
                if (!hits && onStreet && FocusRules.Contains(new FocusCandidate { Zone = it.Zone, Ellipse = it.Ellipse }, wp))
                    at = streetDistance;
                if (at >= nearest) continue;
                nearest = at;
                target = it;
            }
            return target;
        }

        /// <summary>Where the player stands to use a thing: in front of counters, benches and machines, else at its middle.</summary>
        static Vector2 ApproachPoint(Interactable target)
        {
            var goal = target.Ellipse ? target.Zone.center : new Vector2(target.Zone.center.x, target.Zone.center.y - 0.1f);
            if (target.Kind == InteractKind.Restaurant || target.Kind == InteractKind.Bench || target.Kind == InteractKind.Vending)
                goal = new Vector2(target.Zone.center.x, target.Zone.yMax - 0.45f);
            return goal;
        }

        float ringFor;

        void ShowRing(Vector2 worldPos, bool ok)
        {
            ringFor = ok ? 0.4f : 0.3f;
            ringImg.color = ok ? Palette.Lamp : Palette.Hex(0xe0414f);
            ringWorld = worldPos;
            ring.gameObject.SetActive(true);
        }

        Vector2 ringWorld;

        void TickRing(float dt)
        {
            if (ringFor <= 0) return;
            ringFor -= dt;
            if (!rig.TryWorldToScreen(ringWorld, out var sp))
            {
                ringFor = 0;
                ring.gameObject.SetActive(false);
                return;
            }
            ring.anchoredPosition = sp * (1080f / Mathf.Max(1, UiScreen.Height));
            if (ringFor <= 0) ring.gameObject.SetActive(false);
        }

        void StandIfSitting()
        {
            if (Current != State.Sitting) return;
            var z = sitBench != null ? sitBench.Zone.center : (Vector2)world.Player.Feet;
            world.Player.Stand(z);
            Current = State.Explore;
            sitBench = null;
            hints.SetSitting(false);
            audioMix.SitMusicDuckDb = 0;
            audioMix.SitRainBoostDb = 0;
        }

        bool CanPause() => Top == null && (Current == State.Explore || Current == State.Sitting || Current == State.Entering);

        void OpenPause()
        {
            world.Player.ClearDestination();
            pendingInteract = null;
            street.Release();
            Open(OverlayId.Pause);
        }

        // ---------- focus & interactions ----------

        readonly List<FocusCandidate> candidates = new List<FocusCandidate>();

        void UpdateFocus()
        {
            candidates.Clear();
            for (var i = 0; i < world.Interactables.Count; i++)
            {
                var it = world.Interactables[i];
                var on = it.Available();
                if (it.Kind == InteractKind.Puddle && progress.HasFind(it.Id)) on = false;
                candidates.Add(new FocusCandidate { Index = i, Kind = it.Kind, Zone = it.Zone, Ellipse = it.Ellipse, Enabled = on });
            }
            var idx = Current == State.Explore ? FocusRules.Pick(world.Player.Feet, candidates) : -1;
            focus = idx >= 0 ? world.Interactables[idx] : null;
            if (focus != null && Top == null && Current == State.Explore && !interactHintDone && hints.Showing != HintPlate.Kind.Interact)
            {
                if (hints.Showing == HintPlate.Kind.Walk) walkHintDone = true;
                hints.Show(HintPlate.Kind.Interact);
                interactHintAge = 0;
            }
        }

        void Interact(Interactable it)
        {
            if (hints.Showing == HintPlate.Kind.Interact || !interactHintDone)
            {
                interactHintDone = true;
                if (hints.Showing == HintPlate.Kind.Interact) hints.Hide();
            }
            world.Player.ClearDestination();
            world.Player.PlayInteract();
            switch (it.Kind)
            {
                case InteractKind.Restaurant:
                    OpenRestaurant((RestaurantRecord)it.Data);
                    break;
                case InteractKind.Kiosk:
                    Open(OverlayId.Kiosk);
                    break;
                case InteractKind.Portal:
                    Open(OverlayId.OrderPortal);
                    break;
                case InteractKind.Cat:
                {
                    var cat = (CatNpc)it.Data;
                    cat.Greet();
                    var heart = art.Single("world/fx/heart");
                    OneShot.Play(world.FxRoot, clock, new[] { heart }, WorldLook.Lift((Vector2)cat.transform.position + new Vector2(0, 1f), cat.transform.position.y) + new Vector3(0, -0.3f, 0), 0.8f, Order.Fx, 0.8f, 10f / 16f, true);
                    audioMix.PlayAt("sfx-cat-mrrp", cat.transform.position);
                    Invoke(nameof(Purr), 0.35f);
                    RecordFind(it.Id, cat.transform.position);
                    OpenDialogue(it.Name, new[] { MarketFinds.CatLine(it.Id) }, DialogueSkin.Cat,
                        art.Frames("characters/" + (cat.Sheet ?? it.Id), 16, 16)[4], null);
                    break;
                }
                case InteractKind.Person:
                {
                    var person = (StreetPerson)it.Data;
                    var voice = it.Id == "npc-kenta" || it.Id == "npc-ola" ? "sfx-talk-blip-2"
                        : it.Id == "npc-rin" || it.Id == "npc-jun" || it.Id == "npc-pip" ? "sfx-talk-blip-3" : "sfx-talk-blip-1";
                    RecordFind(it.Id, person.transform.position);
                    dialogue.TalkingChanged = on => person.Talking = on;
                    OpenDialogue(it.Name, MarketFinds.PersonLines(it.Id), DialogueSkin.Person,
                        art.Frames("characters/" + MarketFinds.PersonSheet(it.Id), 24, 32)[0], voice);
                    break;
                }
                case InteractKind.Holo:
                {
                    var ad = (HoloAd)it.Data;
                    ad.PlayScan();
                    audioMix.PlayAt("sfx-holo-glitch", ad.transform.position);
                    RecordFind(it.Id, ad.transform.position);
                    Current = State.Dialogue;
                    holoLine = MarketFinds.HoloLine(it.Id);
                    Invoke(nameof(OpenHoloLine), 0.4f);
                    break;
                }
                case InteractKind.WishBoard:
                {
                    var board = (SpriteRenderer)it.Data;
                    var anim = board.GetComponent<SpriteAnim>();
                    if (anim != null) anim.Restart();
                    audioMix.PlayAt("sfx-wish-tag", board.transform.position);
                    RecordFind(it.Id, board.transform.position);
                    Current = State.Dialogue;
                    world.Player.ClearDestination();
                    holoLine = "You hang a little red tag: 'More noodles for everyone.'";
                    Invoke(nameof(OpenWishLine), 0.6f);
                    break;
                }
                case InteractKind.Bottle:
                {
                    var bottle = (SpriteRenderer)it.Data;
                    audioMix.PlayAt("sfx-bottle", bottle.transform.position);
                    RecordFind(it.Id, bottle.transform.position);
                    OpenDialogue("A note", new[] { "A note: 'To whoever finds this: try everything once, and dessert twice.'" }, DialogueSkin.Person, art.Frames("world/props/prop-message-bottle", 16, 16)[0], null);
                    break;
                }
                case InteractKind.Signpost:
                    OpenDialogue(it.Name, new[] { MarketFinds.SignpostLine((string)it.Data) }, DialogueSkin.Person, art.Single("world/props/prop-signpost"), "sfx-talk-blip-1");
                    break;
                case InteractKind.Puddle:
                {
                    var puddle = (SecretPuddle)it.Data;
                    RecordFind(it.Id, puddle.Ellipse.center);
                    FlushFind();
                    break;
                }
                case InteractKind.Bench:
                {
                    sitBench = it;
                    var pivot = (Vector2)it.Data;
                    world.Player.Sit(pivot + new Vector2(0, 5f / 16f));
                    Current = State.Sitting;
                    hints.SetSitting(true);
                    audioMix.SitMusicDuckDb = -4f;
                    audioMix.SitRainBoostDb = 3f;
                    break;
                }
                case InteractKind.Vending:
                    world.DropCan();
                    audioMix.Play("sfx-vending");
                    Invoke(nameof(SodaToast), 0.8f);
                    break;
                case InteractKind.Gate:
                    OpenDialogue("Peekaplate Gate", new[] { "The Peekaplate gate. The market stays open all night." }, DialogueSkin.Person, art.Single("world/buildings/gate-top"), "sfx-talk-blip-1");
                    break;
            }
        }

        string holoLine;

        void OpenHoloLine() => OpenDialogue("Holo ad", new[] { holoLine }, DialogueSkin.Holo, null, null);

        void OpenWishLine() => OpenDialogue("Wish board", new[] { holoLine }, DialogueSkin.Person, art.Frames("world/props/prop-wish-board", 32, 32)[0], null);

        void Purr() => audioMix.Play("sfx-cat-purr");

        void SodaToast() => Toast("A fizzy yuzu soda. Refreshing!", art.Icon("charm"), Palette.Ink);

        void OpenDialogue(string speaker, string[] lines, DialogueSkin skin, Sprite portrait, string voice)
        {
            Current = State.Dialogue;
            world.Player.ClearDestination();
            street.Release();
            if (skin != DialogueSkin.Person) dialogue.TalkingChanged = null;
            // People are drawn ×6; larger art (a signpost, the gate) is scaled down by whole steps to fit the plate.
            var scale = portrait == null ? 6f : Mathf.Clamp(Mathf.Floor(184f / Mathf.Max(portrait.rect.width, portrait.rect.height)), 1f, 6f);
            dialogue.Open(speaker, lines, skin, portrait, scale, voice);
        }

        void OnDialogueFinished()
        {
            dialogue.TalkingChanged = null;
            foreach (var person in world.People.Values) person.Talking = false;
            Current = State.Explore;
            moveLocked = true;
            FlushFind();
            CheckFinale();
        }

        /// <summary>Records a find in the rule step (its toast waits for the overlay that earned it to close).</summary>
        void RecordFind(string id, Vector3 pos)
        {
            var n = progress.AddFind(id);
            if (n <= 0) return;
            pendingFind = n;
            pendingFindLabel = MarketFinds.Label(id);
            pendingFindIcon = art.Icon(MarketFinds.Icon(id));
            pendingFindPos = pos;
        }

        void FlushFind()
        {
            if (pendingFind <= 0) return;
            Toast("Find " + pendingFind + "/" + MarketProgress.FindTotal + ": " + pendingFindLabel, pendingFindIcon, Palette.Ink);
            audioMix.Play("sfx-find");
            var sparkle = art.Frames("world/fx/sparkle", 8, 8, 0.5f, 0.5f);
            for (var i = 0; i < 4; i++)
            {
                var jitter = new Vector2(Random.Range(-8f, 8f), Random.Range(4f, 20f)) / 16f;
                OneShot.Play(world.FxRoot, clock, sparkle, WorldLook.Lift((Vector2)pendingFindPos + jitter, pendingFindPos.y) + new Vector3(0, -0.3f, 0), 0.08f, Order.Fx);
            }
            var unlock = MarketProgress.UnlockAt(pendingFind);
            if (unlock.HasValue)
            {
                var name = MarketProgress.ItemName(unlock.Value.id) + (unlock.Value.coat ? " raincoat" : "");
                Toast("Unlocked: " + name + " — try it at a kiosk", art.Icon("hanger"), Palette.Ink);
                Invoke(nameof(UnlockSound), 0.5f);
            }
            pendingFind = 0;
        }

        void UnlockSound() => audioMix.Play("sfx-unlock");

        // ---------- overlays ----------

        public void Open(OverlayId id, bool returnHere = false)
        {
            var o = overlays[id];
            if (Current == State.Dialogue || Current == State.Title) return;
            if (Top == o) return;
            if (!returnHere)
            {
                // Replace whatever is open.
                for (var i = stack.Count - 1; i >= 0; i--) HideNow(stack[i].overlay);
                stack.Clear();
            }
            else if (Top != null) HideNow(Top);
            world.Player.ClearDestination();
            pendingInteract = null;
            street.Release();
            touch.EndStick();
            stack.Add((o, returnHere));
            ShowOverlay(o);
            if (id != OverlayId.Finale && id != OverlayId.DistrictFinale && id != OverlayId.ArPortal) audioMix.Ui("sfx-menu-open");
            inputLockUntil = Time.unscaledTime + 0.18f;
        }

        void ShowOverlay(Overlay o)
        {
            o.Root.gameObject.SetActive(true);
            o.Root.SetAsLastSibling();
            Ui.GetOrAdd<CanvasGroup>(o.Root).blocksRaycasts = true;
            o.IsOpen = true;
            o.Focus.ShowRing = !touchMode;
            o.OnOpen();
            o.Relayout();
            o.Focus.ShowRing = !touchMode;
            o.Focus.RefreshRing();
            o.PlayOpen();
        }

        void HideNow(Overlay o)
        {
            o.IsOpen = false;
            o.OnClosed();
            o.Root.gameObject.SetActive(false);
        }

        public void CloseTop()
        {
            if (stack.Count == 0) return;
            var (o, returnHere) = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            o.IsOpen = false;
            o.OnClosed();
            Ui.GetOrAdd<CanvasGroup>(o.Root).blocksRaycasts = false; // a closing overlay never eats the next tap
            o.PlayClose(() => { if (!o.IsOpen) o.Root.gameObject.SetActive(false); });
            inputLockUntil = Time.unscaledTime + 0.14f;
            moveLocked = true;
            if (returnHere && stack.Count > 0)
            {
                audioMix.Ui("sfx-ui-back");
                ShowOverlay(stack[stack.Count - 1].overlay);
                return;
            }
            for (var i = stack.Count - 1; i >= 0; i--) HideNow(stack[i].overlay);
            stack.Clear();
            audioMix.Ui("sfx-menu-close");
            CheckFinale();
        }

        void CloseAllOverlays()
        {
            for (var i = stack.Count - 1; i >= 0; i--) HideNow(stack[i].overlay);
            stack.Clear();
        }

        /// <summary>Back on the street after a district's last stamp: its finale card, or the Grand finale after the seventh.</summary>
        void CheckFinale()
        {
            if (Top != null || Current != State.Explore) return;
            var districtDue = false;
            foreach (var d in MarketDistricts.Ids)
            {
                var list = catalog.InDistrict(d);
                if (!progress.DistrictFinaleShown(d) && list.Count > 0 && list.TrueForAll(r => progress.HasStamp(r.Id))) districtDue = true;
            }
            // The stamp that completed it shows first; the card follows once the toast has had its moment.
            if ((progress.FinaleDue || districtDue) && deferred.Count > 0)
            {
                FlushDeferredToasts();
                finaleAt = Time.unscaledTime + 1.6f;
                return;
            }
            if (progress.FinaleDue)
            {
                progress.MarkFinaleShown();
                foreach (var d in MarketDistricts.Ids) progress.MarkDistrictFinale(d);
                Open(OverlayId.Finale);
                audioMix.Play("sfx-grand-finale");
                audioMix.FinaleDuck(4f);
                SpawnFinaleLanterns(6, 6f);
                return;
            }
            foreach (var d in MarketDistricts.Ids)
            {
                if (progress.DistrictFinaleShown(d)) continue;
                var list = catalog.InDistrict(d);
                if (list.Count == 0 || !list.TrueForAll(r => progress.HasStamp(r.Id))) continue;
                progress.MarkDistrictFinale(d);
                Get<DistrictFinaleOverlay>(OverlayId.DistrictFinale).ShowDistrict(d);
                Open(OverlayId.DistrictFinale);
                audioMix.Play("sfx-finale");
                audioMix.FinaleDuck(4.2f);
                SpawnFinaleLanterns(4, 4f);
                return;
            }
        }

        public void OpenRestaurant(RestaurantRecord r)
        {
            var menu = Get<MenuOverlay>(OverlayId.Menu);
            var index = catalog.Restaurants.IndexOf(r);
            var n = progress.AddStamp(r.Id);
            menu.ShowRestaurant(r, index);
            Open(OverlayId.Menu);
            if (n > 0)
            {
                var stamp = art.PackageImage(r.Stamp);
                audioMix.Play("sfx-stamp");
                ToastStamp("Stamp " + n + "/" + catalog.Restaurants.Count + ": " + r.Name, stamp);
                menu.PlayStampLanding(stamp);
            }
        }

        public void OpenDish(DishRecord dish, bool fromTasting)
        {
            var menu = Get<MenuOverlay>(OverlayId.Menu);
            menu.ShowDish(dish, fromTasting);
            Open(OverlayId.Menu, fromTasting);
        }

        public void ToggleSave(DishRecord dish)
        {
            var saved = progress.ToggleSaved(dish.Id);
            audioMix.Play(saved ? "sfx-fav-on" : "sfx-fav-off");
            if (saved) Toast("Saved to your Tasting List", art.Icon("heart"), Palette.Red);
            else Toast("Removed from your Tasting List", art.Icon("heart_outline"), Palette.Red);
        }

        public void SetOutfit(string coat, string hat)
        {
            var coatChanged = coat != progress.Coat;
            var hatChanged = hat != progress.Hat;
            if (!coatChanged && !hatChanged) return;
            progress.SetOutfit(coat, hat);
            world.Player.SetOutfit(coat, hat);
            audioMix.Ui("sfx-ui-select");
            var label = coatChanged ? MarketProgress.ItemName(coat) + " raincoat" : MarketProgress.ItemName(hat);
            Toast("New look: " + label, art.Icon(coatChanged ? "hanger" : hat), Palette.Ink);
        }

        public Sprite PlayerSprite(string coat, string hat, int frame) => art.Frames("characters/player-" + coat + "-" + hat, 16, 24)[frame];

        // ---------- full game: order tray, outfit locks, codes ----------

        readonly OrderTray tray = new OrderTray();
        DishModels models;
        string districtId = MarketDistricts.RainAlley;
        public OrderTray Tray => tray;
        public string DistrictId => districtId;
        public string DistrictName => MarketDistricts.NameOf(districtId);
        public DishModels Models => models ?? (models = new DishModels(art));

        public void AddToOrder(DishRecord dish)
        {
            if (dish == null || tray.QtyOf(dish) > 0) return;
            if (tray.Full)
            {
                audioMix.Ui("sfx-code-bad");
                ToastOver("Your tray is full (6 dishes)", art.Icon("tray"), Palette.Ink);
                return;
            }
            tray.Add(dish);
            audioMix.Ui("sfx-order-add");
            Toast("Added to your order", art.Icon("tray"), Palette.Ink);
            hud.BumpTray();
        }

        public void StepOrder(DishRecord dish, int delta)
        {
            var q = tray.Step(dish, delta);
            if (q < 0) return;
            if (q == 0)
            {
                audioMix.Ui("sfx-order-remove");
                Toast("Removed from your order", art.Icon("tray"), Palette.Ink);
            }
            else audioMix.Ui(delta > 0 ? "sfx-order-add" : "sfx-order-remove");
            hud.BumpTray();
        }

        public void RemoveFromOrder(DishRecord dish)
        {
            if (!tray.Remove(dish)) return;
            audioMix.Ui("sfx-order-remove");
            Toast("Removed from your order", art.Icon("tray"), Palette.Ink);
            hud.BumpTray();
        }

        public void OpenArPortal(DishRecord dish)
        {
            if (dish == null || !overlays.TryGetValue(OverlayId.ArPortal, out var o)) return;
            ((ArPortalOverlay)o).Show(dish);
            Open(OverlayId.ArPortal, true);
        }

        public OrderTicket PlaceOrder()
        {
            if (tray.Count == 0) return null;
            var ticket = new OrderTicket { Number = progress.AddOrder(), Code = MarketCodes.EncodeOrder(tray.CodeLines()), DistrictName = DistrictName };
            foreach (var l in tray.Lines) ticket.Lines.Add((l.Dish, l.Qty));
            tray.Clear();
            audioMix.Play("sfx-order-place");
            audioMix.OrderDuck(1.8f);
            ScheduleHolograms(ticket);
            return ticket;
        }

        public bool TrySetOutfit(string coat, string hat)
        {
            foreach (var id in new[] { coat, hat })
            {
                if (progress.IsUnlocked(id)) continue;
                audioMix.Ui("sfx-code-bad");
                ToastOver("Find " + MarketProgress.Threshold(id) + " to unlock " + MarketProgress.ItemName(id), art.Icon("padlock"), Palette.Ink);
                return false;
            }
            SetOutfit(coat, hat);
            return true;
        }

        public string CurrentMarketCode() => MarketCodes.EncodeMarket(progress.ToSave(catalog.RestaurantIds(), catalog.DishIds()));

        public bool SubmitMarketCode(string typed)
        {
            var save = MarketCodes.DecodeMarket(typed);
            if (save == null) return false;
            audioMix.Ui("sfx-code-ok");
            progress.Restore(save, catalog.RestaurantIds(), catalog.DishIds());
            // Restored stamps never replay their finale cards.
            foreach (var d in MarketDistricts.Ids)
                if (catalog.InDistrict(d).TrueForAll(r => progress.HasStamp(r.Id))) progress.MarkDistrictFinale(d);
            CloseAllOverlays();
            welcomeBack = true;
            EnterMarket();
            return true;
        }

        bool welcomeBack;

        public void BeginNewMarket()
        {
            if (Current != State.Title) return;
            EnterMarket();
        }

        public void OpenCodeEntry()
        {
            if (Current != State.Title || !overlays.ContainsKey(OverlayId.CodeEntry)) return;
            if (!audioMix.Started) audioMix.StartBeds();
            OpenFromTitle(OverlayId.CodeEntry);
        }

        void OpenFromTitle(OverlayId id)
        {
            var o = overlays[id];
            overlayLayer.SetAsLastSibling(); // over the title card
            toasts.transform.SetAsLastSibling();
            rotate.transform.SetAsLastSibling();
            stack.Add((o, false));
            ShowOverlay(o);
            audioMix.Ui("sfx-menu-open");
            inputLockUntil = Time.unscaledTime + 0.18f;
        }

        /// <summary>8 s of world time after placing (paused by Pause), the first 3 dishes turn above the portal the player is at.</summary>
        void ScheduleHolograms(OrderTicket ticket)
        {
            ClearHolograms();
            pendingOrder = ticket;
            orderTimer = 8f;
        }

        readonly List<(string text, Sprite icon, Color tint, bool stamp)> deferred = new List<(string, Sprite, Color, bool)>();
        float finaleAt = -1f;

        /// <summary>Shows a toast on the street. Inside an overlay, which already shows its own feedback, the toast is dropped.</summary>
        public void Toast(string text, Sprite icon, Color tint)
        {
            if (Top != null) return;
            ToastsUnderOverlays();
            toasts.Show(text, icon, tint);
        }

        /// <summary>Street toasts sit under the overlay scrim (GDD layering), so a toast still showing never covers a panel opened next.</summary>
        void ToastsUnderOverlays()
        {
            if (toasts.transform.GetSiblingIndex() > overlayLayer.GetSiblingIndex())
                toasts.transform.SetSiblingIndex(overlayLayer.GetSiblingIndex());
        }

        public void ToastOver(string text, Sprite icon, Color tint)
        {
            toasts.transform.SetAsLastSibling();
            title.transform.SetAsLastSibling();
            rotate.transform.SetAsLastSibling();
            toasts.Show(text, icon, tint);
        }

        /// <summary>The stamp toast waits until the player is back on the street (the menu shows the stamp landing).</summary>
        public void ToastStamp(string text, Sprite stamp)
        {
            if (Top != null) deferred.Add((text, stamp, Color.white, true));
            else toasts.Show(text, stamp, Color.white, true);
        }

        void FlushDeferredToasts()
        {
            if (Top != null || deferred.Count == 0) return;
            ToastsUnderOverlays();
            foreach (var d in deferred) toasts.Show(d.text, d.icon, d.tint, d.stamp);
            deferred.Clear();
        }

        // ---------- ambience ----------

        void UpdateAmbience()
        {
            var feet = world.Player.Feet;
            var near = 99f;
            foreach (var kv in world.RestaurantSound) near = Mathf.Min(near, Vector2.Distance(feet, kv.Value));
            var awning = near < 2.2f || Current == State.Sitting ? 1f : 0f;
            audioMix.SetListener(feet, awning);
        }

        readonly List<(Transform t, float age)> finaleLanterns = new List<(Transform, float)>();

        float lanternLife = 6f;

        void SpawnFinaleLanterns(int count, float life)
        {
            lanternLife = life;
            var frames = art.Frames("world/props/prop-floating-lantern", 8, 12, 0.5f, 0.5f);
            for (var i = 0; i < count; i++)
            {
                var go = new GameObject("FinaleLantern");
                go.transform.SetParent(world.FxRoot, false);
                var spot = world.Player.Feet + new Vector2(-5f + i * 2f + Random.Range(-0.5f, 0.5f), Random.Range(-2f, 1f));
                go.transform.position = new Vector3(spot.x, spot.y, -0.8f);
                go.transform.rotation = WorldLook.Billboard;
                go.transform.localScale = new Vector3(2f, 2f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = WorldLook.Lit;
                sr.sprite = frames[0];
                sr.sortingOrder = Order.Overhead;
                go.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.6f);
                Glow.Create(go.transform, art, clock, go.transform.position + new Vector3(0, -0.1f, 0), Palette.Lamp, 0.4f, 0.5f, Order.OverheadGlow);
                finaleLanterns.Add((go.transform, -i * 0.15f));
            }
        }

        void TickFinaleLanterns(float dt)
        {
            for (var i = finaleLanterns.Count - 1; i >= 0; i--)
            {
                var (t, age) = finaleLanterns[i];
                age += dt;
                if (age >= lanternLife || t == null)
                {
                    if (t != null) Destroy(t.gameObject);
                    finaleLanterns.RemoveAt(i);
                    continue;
                }
                if (age > 0 && !options.ReducedMotion) t.position += new Vector3(Mathf.Sin(age * 2f + i) * 0.2f * dt, 0, -0.9f * dt);
                finaleLanterns[i] = (t, age);
            }
        }

        // ---------- focus loss ----------

        void OnApplicationFocus(bool has)
        {
            // A headset's own session handles pausing (its visibility); entering VR may blur the page.
            if (!started || Application.isEditor || inVr || XrBridge.State == XrBridge.SessionState.Requesting) return;
            if (!has)
            {
                focusLost = true;
                world.Player.ClearDestination();
                pendingInteract = null;
                street.Release();
                moveLocked = true;
                if (Current == State.Travel) travelFocusLost = true;
                else if (Top == null && (Current == State.Explore || Current == State.Sitting)) OpenPause();
                AudioListener.pause = true;
            }
            else if (focusLost)
            {
                focusLost = false;
                AudioListener.pause = false;
            }
        }
    }

    /// <summary>Any press on the title card enters the market; reports whether it was touch.</summary>
    public sealed class TitlePressRelay : MonoBehaviour, IPointerDownHandler
    {
        public System.Action<bool> Pressed;

        public void OnPointerDown(PointerEventData e) =>
            Pressed?.Invoke(e is ExtendedPointerEventData x && x.pointerType == UIPointerType.Touch);
    }
}
