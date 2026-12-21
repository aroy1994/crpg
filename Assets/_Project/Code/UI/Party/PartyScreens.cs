using System;
using System.Linq;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Interface;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// The party screens in the play scene: the character sheet (C), the inventory (I), the stash, merchant and loot
    /// windows, and the level-up and respec screens. Read-only during combat. Rules live in Crpg.Game; this hosts the
    /// views and routes drags between them through <see cref="ItemMover"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class PartyScreens : MonoBehaviour
    {
        [SerializeField] private CombatController combat;
        [SerializeField] private Crpg.Unity.Movement.PartyController partyController;
        [SerializeField] private Camera viewCamera;

        private VisualElement _root;
        private HoverTip _tip;
        private Button _sheetButton;
        private Button _inventoryButton;
        private Button _lootButton;
        private Label _goldLabel;
        private VisualElement _sheetWindow;
        private VisualElement _inventoryWindow;
        private VisualElement _sideWindow;
        private VisualElement _modal;
        private CharacterSheetView _sheet;
        private InventoryView _inventory;
        private SidePanelView _side;
        private float _nextToolbarRefresh;
        private StandingNotes _notes;
        private Crpg.UI.Menu.GameMenuView _gameMenu;
        private bool _hadPendingAction;

        /// <summary>The Esc menu (Resume, Save, Load, Main Menu, Quit).</summary>
        public Crpg.UI.Menu.GameMenuView GameMenu => _gameMenu;

        /// <summary>The approval and reputation notes (S-9).</summary>
        public StandingNotes Notes => _notes;

        public PartyState Party => combat != null && combat.Party != null ? combat.Party : GameSession.PartyForScene();

        public PartyMember SelectedMember => Party.Members[Mathf.Clamp(Selected, 0, Party.Members.Count - 1)];

        public int Selected { get; private set; }

        public bool InCombat => combat != null && combat.InCombat;

        public ItemPlaces Places { get; private set; }

        public HoverTip Tip => _tip;

        public DragDrop Drag { get; private set; }

        /// <summary>True while a window covers the left side (the exploration HUD's activity list steps aside).</summary>
        public bool LeftWindowOpen => SheetOpen || JournalOpen || (_sideWindow != null && _sideWindow.style.display == DisplayStyle.Flex);

        public bool SheetOpen => _sheetWindow != null && _sheetWindow.style.display == DisplayStyle.Flex;

        public bool InventoryOpen => _inventoryWindow != null && _inventoryWindow.style.display == DisplayStyle.Flex;

        public CharacterSheetView Sheet => _sheet;

        public InventoryView Inventory => _inventory;

        public SidePanelView Side => _side;

        /// <summary>The dialogue panel (Yarn's presenter).</summary>
        public Crpg.UI.Dialogue.DialoguePanel Dialogue { get; private set; }

        /// <summary>The level-up screen while it's open (tests drive it).</summary>
        public LevelUpView LevelUp { get; private set; }

        private VisualElement _safe;

        /// <summary>The area every window and screen lives in (O-1), below the HUD's top band and above its bottom band.</summary>
        public VisualElement SafeArea => _safe;

        /// <summary>The top-right toolbar (part of the HUD band).</summary>
        public VisualElement Toolbar { get; private set; }

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.Clear();
            _root.AddToClassList("crpg-root");
            _root.pickingMode = PickingMode.Ignore;
            _tip = new HoverTip(_root);
            Places = new ItemPlaces(Party.Stash, GameSession.Loot, Party.Purse);
            Drag = new DragDrop(this, _root);

            BuildToolbar();

            // O-1: every window and screen lives in the safe area between the HUD's top and bottom bands.
            _safe = UiKit.Box("safe-area");
            _safe.pickingMode = PickingMode.Ignore;
            _root.Add(_safe);
            _sheetWindow = Window("Character", out var sheetBody, "window--left");
            _sheet = new CharacterSheetView(this, sheetBody);
            _inventoryWindow = Window("Inventory", out var inventoryBody, "window--right");
            _inventory = new InventoryView(this, inventoryBody);
            _sideWindow = Window("Stash", out var sideBody, "window--left");
            _side = new SidePanelView(this, sideBody, _sideWindow.Q<Label>(className: "window-title"));
            _journalWindow = Window("Journal", out var journalBody, "window--left");
            Journal = new Crpg.UI.Story.JournalView(journalBody);
            // GG-E: linked terms anywhere open their Encyclopedia page.
            Crpg.UI.Story.EncyclopediaLinks.Party = () => Party;
            Crpg.UI.Story.EncyclopediaLinks.Open = OpenEncyclopedia;
            _campWindow = Window("Camp", out var campBody, "window--right");
            Camp = new Crpg.UI.Story.CampView(campBody);
            _modal = UiKit.Box("modal");
            _modal.style.display = DisplayStyle.None;
            _safe.Add(_modal);
            Dialogue = GetComponent<Crpg.UI.Dialogue.DialoguePanel>();
            if (Dialogue == null)
            {
                Dialogue = gameObject.AddComponent<Crpg.UI.Dialogue.DialoguePanel>();
            }

            Dialogue.Attach(_safe);
            AddCompass();

            // BB-6: the map screen (M), and the followed objective on the compass and at the screen edge.
            AreaMap = new Crpg.UI.Exploration.MapView(this, _safe);
            Objective = new Crpg.UI.Exploration.ObjectiveMarker(this, _root);
            _notes = new StandingNotes(_root);
            _notes.Watch(Party.Standing);
            Crpg.Unity.Session.SaveService.Instance.Message += OnSaveMessage;
            if (Mover != null)
            {
                Mover.MoveRefused += OnMoveRefused;
            }

            Hints = new Crpg.UI.Story.HintPanel(_safe);
            // X-5 (V-4): a hint shown in combat holds the enemies until the player's next action closes it.
            CombatController.HoldEnemyTurns = () => Hints != null && Hints.Showing != null;
            Reading = new Crpg.UI.Story.ReadablePanel(_safe);
            Ending = new Crpg.UI.Story.EndPanel(_safe);
            Mirror = new Crpg.UI.Creation.Appearance.MirrorPanel(_safe);
            _gameMenu = new Crpg.UI.Menu.GameMenuView(_safe, () => InCombat);
            // The Esc menu and conversations both stop the game taking clicks and keys.
            UiPointer.IsMenuOpen = () => (_gameMenu != null && _gameMenu.IsOpen) || Crpg.Unity.Dialogue.DialogueController.IsAnyOpen
                || (AreaMap != null && AreaMap.IsOpen); // BB-6: the map covers the world, so it holds clicks and keys too
            var loadMessage = Crpg.Unity.Session.SaveService.Instance.TakeLoadMessage();
            if (loadMessage != null)
            {
                _notes.ShowText(loadMessage, Time.unscaledTime, loadMessage.Length > 60 ? 15f : StandingNotes.ShowSeconds);
            }
            Party.Standing.Changed += OnStandingChanged;
            Party.Quests.Changed += OnQuestChanged;
            Party.Changed += OnPartyChanged;
            Crpg.Unity.Story.StoryMessages.Posted += OnStoryMessage;

            foreach (var member in Party.Members)
            {
                member.Changed += OnMemberChanged;
            }

            if (combat != null)
            {
                combat.CombatStarted += OnCombatStarted;
                combat.CombatEnded += OnCombatEnded;
            }

            UiPointer.Register(IsOverUi);
            UiPointer.IsTyping = IsTyping;
            Selected = 0;
            RefreshAll();
        }

        private void Start()
        {
            // M7: a chest or cache opened in exploration shows its contents in the loot window.
            var exploration = Crpg.Unity.Exploration.ExplorationController.Instance;
            if (exploration != null)
            {
                exploration.LootReady += OpenLoot;
                exploration.SearchRequested += Search;
            }
        }

        private void OnDestroy()
        {
            Crpg.Unity.Story.StoryMessages.Posted -= OnStoryMessage;
            if (Party != null)
            {
                Party.Quests.Changed -= OnQuestChanged;
                Party.Changed -= OnPartyChanged;
            }

            var exploration = Crpg.Unity.Exploration.ExplorationController.Instance;
            if (exploration != null)
            {
                exploration.LootReady -= OpenLoot;
                exploration.SearchRequested -= Search;
            }
        }

        /// <summary>B-9: the document's root, where the combat HUD sits behind the windows.</summary>
        public VisualElement Root => _root;

        /// <summary>BB-6: the map screen (M).</summary>
        public Crpg.UI.Exploration.MapView AreaMap { get; private set; }

        /// <summary>BB-6: the followed objective on the compass and at the screen edge.</summary>
        public Crpg.UI.Exploration.ObjectiveMarker Objective { get; private set; }

        /// <summary>B-8: the tutorial hint panel.</summary>
        public Crpg.UI.Story.HintPanel Hints { get; private set; }

        /// <summary>T-4: the reading panel for letters and notices.</summary>
        public Crpg.UI.Story.ReadablePanel Reading { get; private set; }

        /// <summary>T-6: the end screen of the first release.</summary>
        public Crpg.UI.Story.EndPanel Ending { get; private set; }

        /// <summary>HH-13: Hesketh's mirror (the look generator after creation).</summary>
        public Crpg.UI.Creation.Appearance.MirrorPanel Mirror { get; private set; }

        private void OnDisable()
        {
            Hints?.Detach();
            CombatController.HoldEnemyTurns = null;
            Reading?.Detach();
            Ending?.Detach();
            Mirror?.Detach();
            UiPointer.Unregister(IsOverUi);
            UiPointer.IsTyping = () => false;
            UiPointer.IsMenuOpen = () => false;
            _notes?.Watch(null);
            if (Crpg.Unity.Session.SaveService.Current != null)
            {
                Crpg.Unity.Session.SaveService.Current.Message -= OnSaveMessage;
            }

            if (Mover != null)
            {
                Mover.MoveRefused -= OnMoveRefused;
            }
            Party.Standing.Changed -= OnStandingChanged;
            foreach (var member in Party.Members)
            {
                member.Changed -= OnMemberChanged;
            }

            if (combat != null)
            {
                combat.CombatStarted -= OnCombatStarted;
                combat.CombatEnded -= OnCombatEnded;
            }
        }

        /// <summary>Keeps an open Standing tab current when something changes it from outside (dialogue, quests).</summary>
        private void OnStandingChanged(Crpg.Game.Story.StandingChange change)
        {
            if (SheetOpen && _sheet.Tab == SheetTab.Standing)
            {
                _refreshStanding = true;
            }
        }

        private bool _refreshStanding;

        /// <summary>
        /// Esc backs out one step: the Save/Load screen, then the menu; otherwise it closes open windows; with nothing
        /// open it opens the menu. In combat, the Esc that cancels a chosen action doesn't also open the menu.
        /// </summary>
        private void OnEscape()
        {
            // BB-6: the map is the top layer when it is open.
            if (AreaMap.IsOpen)
            {
                AreaMap.Close();
                return;
            }

            if (_gameMenu.IsOpen)
            {
                if (_gameMenu.Screen != null)
                {
                    _gameMenu.Screen.Close();
                }
                else
                {
                    _gameMenu.Close();
                }

                return;
            }

            var anythingOpen = SheetOpen || InventoryOpen || JournalOpen || CampOpen || _sideWindow.style.display == DisplayStyle.Flex || _modal.style.display == DisplayStyle.Flex;
            if (anythingOpen && !InCombat)
            {
                CloseAll();
            }
            else if (!(InCombat && _hadPendingAction))
            {
                _gameMenu.Open();
            }
        }

        private void LateUpdate()
        {
            // Z-2 (R5-15): an open spell list or More row counts too: Esc closes that first (the combat HUD does it).
            _hadPendingAction = combat != null && combat.InCombat && (combat.PendingAction != null || combat.HasOpenHudMenu);
            _notes?.SetWindowsOpen(SheetOpen || InventoryOpen || JournalOpen || CampOpen || (_sideWindow != null && _sideWindow.style.display == DisplayStyle.Flex));
        }

        private void OnSaveMessage(string line) => _notes?.ShowText(line, Time.unscaledTime);

        /// <summary>P-1 (fix 5): a click the party can't walk to says so, rather than vanishing.</summary>
        public const string CantGoThere = "Can't go there.";

        private void OnMoveRefused(Vector2 screen)
        {
            // Z-4: the same click already said "the door is locked"; that line stays.
            if (Time.frameCount != _doorNoteFrame)
            {
                _notes?.ShowText(CantGoThere, Time.unscaledTime, 1.5f);
            }

            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiError); // BB-3
        }

        private int _doorNoteFrame = -1;

        private Crpg.Unity.Movement.PartyController Mover => partyController != null ? partyController : (partyController = FindAnyObjectByType<Crpg.Unity.Movement.PartyController>());

        // ---- M5: journal, camp and story toasts ----

        private VisualElement _journalWindow;
        private VisualElement _campWindow;

        public Crpg.UI.Story.JournalView Journal { get; private set; }

        public Crpg.UI.Story.CampView Camp { get; private set; }

        public bool JournalOpen => _journalWindow != null && _journalWindow.style.display == DisplayStyle.Flex;

        public bool CampOpen => _campWindow != null && _campWindow.style.display == DisplayStyle.Flex;

        public void ToggleJournal() => OpenJournal(!JournalOpen);

        /// <summary>GG-E: opens the Journal's Encyclopedia on a page (in the background: only into its history).</summary>
        public void OpenEncyclopedia(string pageId, bool background = false)
        {
            Journal.ShowEncyclopedia(pageId, background);
            if (background)
            {
                Say("Added to the Encyclopedia's history.");
                return;
            }

            OpenJournal(true);
        }

        public void OpenJournal(bool open)
        {
            if (open)
            {
                Show(_sheetWindow, false);
                Show(_sideWindow, false);
                Show(_campWindow, false);
                Journal.Refresh(Party);
            }

            Show(_journalWindow, open);
        }

        public void OpenCamp()
        {
            CloseAll();
            Camp.Reset();
            Camp.Refresh(Party);
            Show(_campWindow, true);
        }

        private void OnQuestChanged(Crpg.Game.Story.QuestEvent change)
        {
            if (JournalOpen)
            {
                Journal.Refresh(Party);
            }
        }

        private void OnPartyChanged()
        {
            foreach (var member in Party.Members)
            {
                member.Changed -= OnMemberChanged;
                member.Changed += OnMemberChanged;
            }

            Selected = Mathf.Clamp(Selected, 0, Party.Members.Count - 1);
            _refreshStanding = true;
            if (CampOpen)
            {
                Camp.Refresh(Party);
            }
        }

        private void OnStoryMessage(string line) => _notes?.ShowText(line, Time.unscaledTime);

        /// <summary>
        /// P-4 fix 22: a small compass. The camera never turns, so it's set once: north (+Z) drawn turned from screen-up by
        /// the camera's fixed heading.
        /// </summary>
        private void AddCompass()
        {
            var rig = FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            if (rig == null)
            {
                return;
            }

            var compass = UiKit.Box("compass");
            compass.pickingMode = PickingMode.Ignore;
            var needle = UiKit.Box("compass-needle");
            needle.pickingMode = PickingMode.Ignore;
            needle.Add(UiKit.Label("N", "compass-north"));
            needle.Add(UiKit.Label("▲", "compass-arrow"));
            needle.style.rotate = new Rotate(new Angle(-rig.Yaw, AngleUnit.Degree));
            compass.Add(needle);
            _root.Add(compass);
        }

        private void Update()
        {
            // B-1: a dream hides the toolbar and holds toasts back until it ends.
            var hidden = Crpg.Unity.Interface.HudLayout.HudHidden;
            if (Toolbar != null)
            {
                Toolbar.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            }

            // BB-1: toasts also wait while the end screen is up; they were drawn across its title.
            _notes?.Tick(Time.unscaledTime, hidden || (Ending != null && Ending.IsOpen));
            if (!hidden)
            {
                Hints?.Tick(Party, Time.unscaledTime, !InCombat && !Crpg.Unity.Dialogue.DialogueController.IsAnyOpen);
            }

            if (_refreshStanding)
            {
                _refreshStanding = false;
                _sheet.Refresh();
            }

            Objective?.Tick();

            // A conversation owns the keyboard and mouse until it ends (its panel handles Space, 1-9 and clicks).
            if (Crpg.Unity.Dialogue.DialogueController.IsAnyOpen)
            {
                if (AreaMap != null && AreaMap.IsOpen)
                {
                    AreaMap.Close();
                }

                Hover(null);
                HideTravelButton(); // PT-3
                // FF-8: passing lines clear while a conversation is up.
                _barks?.Tick(viewCamera);
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && !IsTyping())
            {
                if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.CharacterSheet) && !_gameMenu.IsOpen)
                {
                    ToggleSheet();
                }

                if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.Inventory) && !_gameMenu.IsOpen)
                {
                    ToggleInventory();
                }

                if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.Journal) && !_gameMenu.IsOpen)
                {
                    ToggleJournal();
                }

                // BB-6: M opens and closes the map (not over the Esc menu, nor over a level-up or respec in progress,
                // which opening the map would throw away).
                if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.AreaMap) && !_gameMenu.IsOpen
                    && _modal.style.display != DisplayStyle.Flex)
                {
                    AreaMap.Toggle();
                    Objective.Refresh();
                }

                if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.Menu))
                {
                    OnEscape();
                }

                // Owner, 2026-12-18: More (F1) opens the Encyclopedia page for whatever is under the pointer.
                if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.More) && !_gameMenu.IsOpen)
                {
                    Crpg.UI.Story.EncyclopediaMore.TryOpen();
                }
            }

            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                Hints.OnPlayerAction(Time.unscaledTime, mouse.position.ReadValue());
            }
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                Hints.OnPlayerAction(Time.unscaledTime);
            }

            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                _talkTarget = null;
                _searchTarget = null;
                Examine(mouse.position.ReadValue());
            }

            _barks ??= new BarkOverlay(_root);
            Barks = _barks;
            _barks.Tick(viewCamera);
            _awareness ??= new AwarenessOverlay(_root);
            Awareness = _awareness;
            _awareness.Tick(viewCamera, InCombat);
            _highlight ??= new HighlightOverlay(_root);
            _highlight.Tick(!InCombat && (ForceHighlight || Crpg.Unity.Settings.GameInput.Held(Crpg.Unity.Settings.GameInput.Highlight)), viewCamera);
            AreaMap.Tick();
            TickTalk();
            TickSearch();
            if (!InCombat && Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.Interact))
            {
                SearchNearest();
            }

            Hover(mouse != null && !InCombat && !UiPointer.IsOver(mouse.position.ReadValue()) ? mouse.position.ReadValue() : (Vector2?)null);
            TickWays(); // PT-3: the Travel button at a way out, and the first-time door and travel tips
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !InCombat && !UiPointer.IsOver(mouse.position.ReadValue()))
            {
                ClickWorld(mouse.position.ReadValue());
            }

            if (Time.unscaledTime >= _nextToolbarRefresh)
            {
                _nextToolbarRefresh = Time.unscaledTime + 0.25f;
                RefreshToolbar();
            }
        }

        // ---- Opening and closing ----

        public void ToggleSheet() => Show(_sheetWindow, !SheetOpen);

        public void ToggleInventory() => Show(_inventoryWindow, !InventoryOpen);

        public void OpenSheet() => Show(_sheetWindow, true);

        public void OpenInventory() => Show(_inventoryWindow, true);

        public void OpenStash()
        {
            Places.Merchant = null;
            _side.ShowStash();
            OpenSide();
        }

        /// <summary>GG-5: the open shop's data (null for a shop without any).</summary>
        public Crpg.Data.MerchantData ShopData { get; private set; }

        /// <summary>GG-6: tries a haggle on one item, once per visit; says how it went.</summary>
        public string Haggle(Crpg.Data.ItemData item, string skillId)
        {
            var shop = Places.Merchant;
            if (shop == null || ShopData == null || shop.Haggles.ContainsKey(item.Id))
            {
                return "You've had your say on that one.";
            }

            var settings = Crpg.Game.Trade.Economy.Settings(ContentSource.Registry);
            var haggler = SelectedMember;
            var result = Crpg.Game.Trade.Economy.Haggle(haggler, skillId, ShopData.Level, Crpg.Unity.Exploration.ExplorationController.Instance?.Roller ?? new Crpg.Rules.Dice.RandomDiceRoller());
            shop.Haggles[item.Id] = Crpg.Game.Trade.Economy.HaggleShift(result.Degree, settings);
            if (skillId == Crpg.Game.Trade.Economy.IntimidationSkill && !string.IsNullOrEmpty(ShopData.Keeper))
            {
                Party.People.Remember(ShopData.Keeper, "rude");
            }

            return result.Degree switch
            {
                Crpg.Rules.Checks.DegreeOfSuccess.CriticalSuccess => $"{haggler.Name} talks the price well down.",
                Crpg.Rules.Checks.DegreeOfSuccess.Success => $"{haggler.Name} gets a little off.",
                Crpg.Rules.Checks.DegreeOfSuccess.CriticalFailure => $"{haggler.Name} offends the keeper. The price goes up.",
                _ => "The keeper won't budge.",
            };
        }

        public void OpenMerchant(string merchantName, string[] stockIds, string merchantId = null)
        {
            var figure = merchantName;
            var registry = ContentSource.Registry;
            if (!string.IsNullOrEmpty(merchantId) && registry.TryGet<Crpg.Data.MerchantData>(merchantId, out var data))
            {
                merchantName = data.Name;
                stockIds = data.Stock.ToArray();
            }

            var buysTouched = !string.IsNullOrEmpty(merchantId) && registry.TryGet<Crpg.Data.MerchantData>(merchantId, out var shop) && shop.BuysTouched;
            Places.Merchant = new Merchant(merchantName, Merchant.OffersFrom(stockIds, registry)) { BuysTouched = buysTouched };
            // FF-2: a keeper who remembers the party kindly (or not) prices accordingly.
            var keeper = Crpg.Unity.World.PeopleBook.Find(figure) ?? Crpg.Unity.World.PeopleBook.Find(merchantName);
            Places.Merchant.PriceFactor = Crpg.Game.World.PeopleReactions.PriceFactor(keeper, Party, Crpg.Unity.World.PeopleBook.Settings);
            // FF-15: market day's food is cheaper.
            var marketScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var shopper = Party;
            Places.Merchant.ItemFactor = id => Crpg.Game.World.TownEvents.FoodFactor(shopper, marketScene, id);
            // GG-5 and GG-6: stock that runs out, prices that move with the story, haggling, what the keeper buys.
            ShopData = string.IsNullOrEmpty(merchantId) ? null : registry.TryGet<Crpg.Data.MerchantData>(merchantId, out var economyShop) ? economyShop : null;
            if (ShopData != null)
            {
                Crpg.Game.Trade.ShopEconomy.Wire(Places.Merchant, ShopData, shopper, registry, Places.Merchant.PriceFactor, Places.Merchant.ItemFactor);
            }

            _side.TalkNode = Crpg.Unity.World.TalkRoute.For(null, figure).Node ?? Crpg.Unity.World.TalkRoute.For(null, merchantName).Node;
            _side.ShowMerchant(Places.Merchant);
            OpenSide();
        }

        public void OpenLoot()
        {
            Places.Merchant = null;
            _side.ShowLoot();
            OpenSide();
        }

        /// <summary>U-1: closes the windows and opens the companion's current conversation.</summary>
        public bool TalkTo(PartyMember member)
        {
            var director = Crpg.Unity.Story.StoryDirector.Instance;
            if (director == null || !director.TalkTo(member))
            {
                return false;
            }

            CloseAll();
            return true;
        }

                public void CloseAll()
        {
            Show(_journalWindow, false);
            Show(_campWindow, false);
            Show(_sheetWindow, false);
            Show(_inventoryWindow, false);
            Show(_sideWindow, false);
            CloseModal();
            Places.Merchant = null;
        }

        public void Select(int index)
        {
            Selected = Mathf.Clamp(index, 0, Party.Members.Count - 1);
            RefreshAll();
        }

        public void OpenLevelUp(PartyMember member)
        {
            if (InCombat || !member.CanLevelUp)
            {
                return;
            }

            _modal.Clear();
            LevelUp = new LevelUpView(this, _modal, member);
            _modal.style.display = DisplayStyle.Flex;
        }

        /// <summary>The prepared caster's Prepare Spells screen (out of combat only).</summary>
        public void OpenPrepareSpells(PartyMember member)
        {
            if (InCombat || member.Spells == null || !member.Spells.IsPrepared)
            {
                return;
            }

            _modal.Clear();
            PrepareSpells = new PrepareSpellsView(this, _modal, member);
            _modal.style.display = DisplayStyle.Flex;
        }

        /// <summary>The spellbook (wizard), repertoire (sorcerer) or preparable list (cleric), read-only.</summary>
        public void OpenSpellbook(PartyMember member)
        {
            if (member.Spells == null || !member.Spells.IsCaster)
            {
                return;
            }

            _modal.Clear();
            var root = UiFrame.Apply(UiKit.Box("creation"), UiFrame.Wood); // QB-8
            var header = UiFrame.AsHeader(UiKit.Box("creation-header"));
            header.Add(UiKit.Label($"{member.Name}: {SpellbookView.Title(member.Spells)}", "screen-title"));
            header.Add(UiKit.Button("Close", CloseModal, "crpg-button--quiet"));
            root.Add(header);
            var book = SpellbookView.Build(ContentSource.Registry, member.Spells, _tip);
            book.AddToClassList("options");
            root.Add(book);
            _modal.Add(root);
            _modal.style.display = DisplayStyle.Flex;
        }

        public PrepareSpellsView PrepareSpells { get; private set; }

        public void OpenRespec(PartyMember member)
        {
            if (InCombat)
            {
                return;
            }

            _modal.Clear();
            var fee = Respec.Fee(member.Level);
            var draft = new Crpg.Game.Characters.CharacterDraft(ContentSource.Registry);
            var view = new Crpg.UI.Creation.CreationView(ContentSource.Registry, _modal, draft, $"Respec {member.Name} (keeps level and XP; fee {Purse.Format(fee)})", "Respec", _tip);
            view.Cancelled += CloseModal;
            view.Finished += d =>
            {
                if (!Respec.TryApply(member, d.ToBuild(member.Build.Id), Party.Purse))
                {
                    view.Root.Q<Label>(className: "problems").text = $"The party can't pay the {Purse.Format(fee)} fee.";
                    return;
                }

                CloseModal();
                RefreshAll();
            };
            _modal.style.display = DisplayStyle.Flex;
        }

        public void CloseModal()
        {
            _modal.Clear();
            _modal.style.display = DisplayStyle.None;
            LevelUp = null;
            PrepareSpells = null;
            _tip.Hide();
        }

        // ---- Refreshing ----

        public void RefreshAll()
        {
            _tip?.Hide();
            Selected = Mathf.Clamp(Selected, 0, Party.Members.Count - 1);
            foreach (var window in new[] { _sheetWindow, _inventoryWindow, _sideWindow })
            {
                FillMemberTabs(window);
            }

            _sheet?.Refresh();
            _inventory?.Refresh();
            _side?.Refresh();
            RefreshToolbar();
        }

        /// <summary>Shows a short message in the inventory and side windows (why a move didn't work).</summary>
        public void Say(string message)
        {
            _inventory?.Say(message);
            _side?.Say(message);
        }

        private void OnMemberChanged(PartyMember member) => RefreshAll();

        private void OnCombatStarted()
        {
            Show(_sideWindow, false);
            CloseModal();
            Places.Merchant = null;
            RefreshAll();
        }

        private void OnCombatEnded(Crpg.Game.Combat.EncounterState state) => RefreshAll();

        private void RefreshToolbar()
        {
            if (_lootButton == null)
            {
                return;
            }

            var loot = GameSession.Loot;
            Places = Places.Loot == loot ? Places : new ItemPlaces(Party.Stash, loot, Party.Purse, Places.Merchant);
            (_lootButton.parent ?? _lootButton).style.display = loot.IsEmpty || InCombat ? DisplayStyle.None : DisplayStyle.Flex;
            _lootButton.text = $"Loot ({loot.Items.Count} items{(loot.Copper > 0 ? ", " + Purse.Format(loot.Copper) : string.Empty)})";
            var levelUps = Party.Members.Count(m => m.CanLevelUp);
            _sheetButton.text = levelUps > 0 && !InCombat ? $"Character (C) · Level up! ({levelUps})" : "Character (C)";
            _sheetButton.EnableInClassList("crpg-button--primary", levelUps > 0 && !InCombat);
            _goldLabel.text = Party.Purse.ToString();
        }

        // ---- Building ----

        private void BuildToolbar()
        {
            var bar = UiKit.Box("toolbar");
            _goldLabel = UiKit.Label(string.Empty, "gold");
            _sheetButton = UiKit.Button("Character (C)", ToggleSheet);
            _inventoryButton = UiKit.Button("Inventory (I)", ToggleInventory);
            _lootButton = UiKit.Button("Loot", OpenLoot, "crpg-button--primary");
            bar.Add(_goldLabel);
            // QB-8: framed icons on the toolbar buttons.
            bar.Add(UiIcons.Beside(_lootButton, "loot"));
            bar.Add(UiIcons.Beside(_sheetButton, "character"));
            bar.Add(UiIcons.Beside(_inventoryButton, "inventory"));
            _root.Add(bar);
            Toolbar = bar;
        }

        private VisualElement Window(string title, out VisualElement body, string placement)
        {
            // QB-8: every party window (sheet, inventory, journal, stash, camp) in the one painted frame, header and title.
            var window = UiFrame.Apply(UiKit.Box("window"), UiFrame.Wood);
            window.AddToClassList(placement);
            var header = UiFrame.AsHeader(UiKit.Box("window-header"));
            header.Add(UiFrame.AsTitle(UiKit.Label(title, "window-title")));
            header.Add(UiKit.Box("member-tabs"));
            var close = UiKit.Button("×", () => Show(window, false), "crpg-button--quiet");
            header.Add(close);
            window.Add(header);
            body = UiKit.Box("window-body");
            window.Add(body);
            window.style.display = DisplayStyle.None;
            _safe.Add(window);
            return window;
        }

        /// <summary>Party portraits along a window's top: click to show that member, drop an item to give it to them.</summary>
        private void FillMemberTabs(VisualElement window)
        {
            var tabs = window?.Q(className: "member-tabs");
            if (tabs == null)
            {
                return;
            }

            tabs.Clear();
            for (var i = 0; i < Party.Members.Count; i++)
            {
                var index = i;
                var member = Party.Members[i];
                var tab = new Button();
                UiKit.ActOnPress(tab, () => Select(index));
                tab.AddToClassList("member-tab");
                tab.EnableInClassList("member-tab--selected", index == Selected);
                var image = new Image { image = PortraitLibrary.For(member.Build), scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
                image.AddToClassList("member-tab-image");
                tab.Add(image);
                var name = UiKit.Label(member.Name, "member-tab-name");
                name.pickingMode = PickingMode.Ignore;
                tab.Add(name);
                if (member.CanLevelUp)
                {
                    tab.Add(UiKit.Label("▲", "member-tab-level"));
                }

                if (member.HeroPoints.Current > 0)
                {
                    var pips = UiKit.Label(new string('◆', member.HeroPoints.Current), "member-tab-hero");
                    pips.pickingMode = PickingMode.Ignore;
                    tab.Add(pips);
                }

                tab.userData = DropTarget.OnMember(member);
                if (Crpg.Unity.Story.StoryDirector.TalkNodeFor(Party, member) != null)
                {
                    // U-1: right-click a companion's portrait to talk to them.
                    tab.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button == 1)
                        {
                            TalkTo(member);
                        }
                    });
                }

                // QB-13: the tab's hover box (VisualElement.tooltip only shows in the Editor).
                var talks = Crpg.Unity.Story.StoryDirector.TalkNodeFor(Party, member) != null;
                _tip?.Attach(tab, () => MemberTabTip(member, talks));
                tabs.Add(tab);
            }
        }

        /// <summary>QB-13: a member tab's hover box: the name, then what the marks on the tab mean, and the talk hint.</summary>
        public static string MemberTabTip(PartyMember member, bool canTalk)
        {
            var lines = new System.Collections.Generic.List<string> { $"<b>{member.Name}</b>" };
            var points = member.HeroPoints.Current;
            if (points > 0)
            {
                lines.Add($"◆ {points} hero point{(points == 1 ? string.Empty : "s")}");
            }

            if (member.CanLevelUp)
            {
                lines.Add("▲ Ready to level up");
            }

            if (canTalk)
            {
                lines.Add($"Right-click to talk to {member.Name}");
            }

            return string.Join("\n", lines);
        }

        private void OpenSide()
        {
            Show(_sheetWindow, false);
            Show(_sideWindow, true);
            Show(_inventoryWindow, true);
            RefreshAll();
        }

        private void Show(VisualElement window, bool visible)
        {
            if (window == null)
            {
                return;
            }

            // BB-3: a window that really opens or shuts says so (asking for the state it already has is silent).
            if ((window.style.display == DisplayStyle.Flex) != visible)
            {
                Crpg.Unity.Audio.AudioDirector.Play(visible ? Crpg.Game.Audio.AudioIds.UiOpen : Crpg.Game.Audio.AudioIds.UiClose);
            }

            window.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible)
            {
                // BB-6: a window opened by its key would sit hidden under the map.
                if (AreaMap != null && AreaMap.IsOpen)
                {
                    AreaMap.Close();
                }

                // The sheet and the side window share the left side of the screen.
                if (window == _sheetWindow)
                {
                    _sideWindow.style.display = DisplayStyle.None;
                    Places.Merchant = null;
                }

                RefreshAll();
            }

            _tip.Hide();
        }

        /// <summary>
        /// U-3: the interactable under the pointer brightens (null: nothing is hovered). Z-1 (D17): its name shows
        /// beside the pointer too, in release builds as well; a building or camp with a <see cref="PlaceName"/> shows its.
        /// </summary>
        private void Hover(Vector2? screen)
        {
            Interactable hovered = null;
            string name = null;
            if (screen.HasValue && viewCamera != null)
            {
                var ray = viewCamera.ScreenPointToRay(screen.Value);
                if (Crpg.Unity.World.WorldPick.Raycast(ray, out var hit, usablePastParty: true)) // H-15: out of a fight only
                {
                    hovered = hit.collider.GetComponentInParent<Interactable>();
                }

                name = hovered != null ? hovered.HoverText : Crpg.Unity.World.WorldPick.PlaceUnder(ray)?.DisplayName;
            }

            // The More key: a person or creature pointed at opens its page (combat sets its own, from the target).
            if (!InCombat)
            {
                var page = hovered != null ? Crpg.UI.Story.EncyclopediaMore.PageNamed(hovered.DisplayName) : null;
                Crpg.UI.Story.EncyclopediaMore.PointInWorld(page);
                name = Crpg.UI.Story.EncyclopediaMore.WithHint(name, page);
            }

            ShowHoverName(name, screen);
            _hoverName?.EnableInClassList("hover-name--steal", hovered != null && hovered.Owned);

            // PT-1: pointing at a usable thing changes the cursor and shows its name; the thing itself doesn't light up
            // (only the Highlight key does that).
            Crpg.Unity.World.GameCursor.Show(hovered != null, hovered != null && hovered.Owned, hovered != null && hovered.IsDoorway);
            HoverWay(hovered); // PT-3: a door brightens; a way out keeps its Travel button up a moment
            _hovered = hovered;
        }

        private Interactable _hovered;
        private Label _hoverName;

        private HighlightOverlay _highlight;
        private BarkOverlay _barks;
        private AwarenessOverlay _awareness;

        /// <summary>GG-0: the marks over watchers (tests).</summary>
        public AwarenessOverlay Awareness { get; private set; }

        /// <summary>FF-8: the bark bubbles on show (tests read them).</summary>
        public static BarkOverlay Barks { get; private set; }

        /// <summary>DD-6: shows the Alt overlay without the key (tests and screenshots).</summary>
        public bool ForceHighlight { get; set; }

        /// <summary>DD-6: the Alt overlay (for tests).</summary>
        public HighlightOverlay Highlight => _highlight;

        /// <summary>DD-6: right-click on a key object shows its examine line in the hint box.</summary>
        private void Examine(Vector2 screen)
        {
            if (InCombat || viewCamera == null || UiPointer.IsOver(screen))
            {
                return;
            }

            // The nearest thing with a line under the pointer. An examinable prop's own box is a trigger (it blocks
            // nothing), so triggers count here; the first solid thing without a line (a wall, the ground) ends the look.
            foreach (var hit in Physics.RaycastAll(viewCamera.ScreenPointToRay(screen), 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                .OrderBy(h => h.distance))
            {
                var examinable = hit.collider.GetComponentInParent<Crpg.Unity.Exploration.Examinable>();
                if (examinable != null)
                {
                    ShowExamine(examinable);
                    return;
                }

                if (!hit.collider.isTrigger && !Crpg.Unity.World.WorldPick.IsFadedAway(hit.collider))
                {
                    return;
                }
            }
        }

        /// <summary>Shows an examine line in the hint box for a while.</summary>
        public void ShowExamine(Crpg.Unity.Exploration.Examinable examinable)
        {
            LastExamine = examinable.Line;
            _notes?.ShowText(examinable.Line, Time.unscaledTime, 9f);
        }

        /// <summary>The last examine line shown (for tests).</summary>
        public string LastExamine { get; private set; }

        /// <summary>The name showing beside the pointer (null: none). For tests.</summary>
        public string HoverName => _hoverName != null && _hoverName.style.display == DisplayStyle.Flex ? _hoverName.text : null;

        private void ShowHoverName(string name, Vector2? screen)
        {
            if (string.IsNullOrEmpty(name) || !screen.HasValue || _root?.panel == null)
            {
                if (_hoverName != null)
                {
                    _hoverName.style.display = DisplayStyle.None;
                }

                return;
            }

            if (_hoverName == null)
            {
                _hoverName = new Label { pickingMode = PickingMode.Ignore };
                _hoverName.AddToClassList("hover-name");
                _root.Add(_hoverName);
            }

            var panel = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.Value.x, Screen.height - screen.Value.y));
            var local = _root.WorldToLocal(panel);
            var width = _root.layout.width;
            _hoverName.text = name;
            _hoverName.style.left = !float.IsNaN(width) && local.x + 340f > width ? Mathf.Max(0f, local.x - 330f) : local.x + 18f;
            _hoverName.style.top = Mathf.Max(0f, local.y - 34f);
            _hoverName.style.display = DisplayStyle.Flex;
        }

        // ---- Z-1 (R5-9): walking up to someone before talking ----

        /// <summary>The hero talks from this close (meters; 15 feet).</summary>
        public const float TalkReach = 3f;

        private Interactable _talkTarget;
        private float _talkStarted;

        /// <summary>The person the hero is walking over to talk to (null: nobody). For tests.</summary>
        public Interactable WalkingToTalkTo => _talkTarget;

        private void Talk(Interactable person)
        {
            var leader = Mover?.Leader;
            if (leader == null || FlatDistance(leader.transform.position, person.transform.position) <= TalkReach)
            {
                StartTalk(person);
                return;
            }

            // Walk over first: nobody starts a conversation from across the street.
            Mover.Selection.SelectOnly(Crpg.Game.Movement.PartySelection.LeaderSlot);
            Mover.RefreshSelection();
            var away = leader.transform.position - person.transform.position;
            away.y = 0f;
            if (!Mover.OrderMove(person.transform.position + (away.normalized * 1.4f)))
            {
                // Nowhere to stand beside them (behind a counter): talk from here rather than not at all.
                StartTalk(person);
                return;
            }

            _talkTarget = person;
            _talkStarted = Time.unscaledTime;
        }

        private void StartTalk(Interactable person)
        {
            _talkTarget = null;
            CloseAll();
            // FF-3: townsfolk open on their Ask-about; story people get it after their own talk.
            var route = Crpg.Unity.World.TalkRoute.For(person.YarnNode, person.DisplayName);
            FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>()?.StartConversation(route.Node, person.DisplayName, route.FollowUp);
        }

        private void TickTalk()
        {
            if (_talkTarget == null)
            {
                return;
            }

            var leader = Mover?.Leader;
            if (leader == null || !_talkTarget.isActiveAndEnabled || InCombat)
            {
                _talkTarget = null;
                return;
            }

            var distance = FlatDistance(leader.transform.position, _talkTarget.transform.position);
            if (distance <= TalkReach)
            {
                var person = _talkTarget;
                leader.Agent.ResetPath();
                StartTalk(person);
            }
            else if (Time.unscaledTime - _talkStarted > 0.5f && !leader.IsMoving)
            {
                // The walk ended as near as the ground allows: close enough to call across, or give up.
                var person = _talkTarget;
                _talkTarget = null;
                if (distance <= TalkReach * 2.5f)
                {
                    StartTalk(person);
                }
            }
        }

        // ---- DD-3: searching bodies (and, from DD-4, containers and pickups) ----

        private Crpg.Unity.Exploration.Searchable _searchTarget;
        private float _searchStarted;

        /// <summary>The thing the party is walking over to search (null: none). For tests.</summary>
        public Crpg.Unity.Exploration.Searchable WalkingToSearch => _searchTarget;

        /// <summary>Searches something: at once when the leader is beside it, otherwise after walking over. Never in a fight.</summary>
        public void Search(Crpg.Unity.Exploration.Searchable thing)
        {
            if (thing == null)
            {
                return;
            }

            if (InCombat)
            {
                Say("There's no time to search during a fight.");
                return;
            }

            var leader = Mover?.Leader;
            if (leader == null || FlatDistance(leader.transform.position, thing.transform.position) <= Crpg.Unity.Exploration.Searchable.Reach)
            {
                OpenSearch(thing);
                return;
            }

            _talkTarget = null;
            WalkBeside(thing.transform.position);
            _searchTarget = thing;
            _searchStarted = Time.unscaledTime;
        }

        /// <summary>Opens a thing's own search window (its pile, its name) and marks it searched.</summary>
        public void OpenSearch(Crpg.Unity.Exploration.Searchable thing)
        {
            _searchTarget = null;
            if (thing.IsPickup)
            {
                PickUp(thing);
                return;
            }

            if (thing.IsLocked)
            {
                Crpg.Unity.Exploration.ExplorationController.Instance?.Select(thing.GetComponent<Crpg.Unity.Exploration.LockedContainer>());
                return;
            }

            if (JudgeTheft(thing))
            {
                return; // the sergeant is here first
            }

            thing.PlayOpen();
            thing.MarkSearched();
            GameSession.OpenPile(thing.Pile, thing.Title);
            thing.Pile.Changed -= thing.Refresh;
            thing.Pile.Changed += thing.Refresh;
            Places = new ItemPlaces(Party.Stash, GameSession.Loot, Party.Purse);
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.Loot);
            OpenLoot();
            OpenInventory();
        }

        /// <summary>
        /// DD-5: taking something that belongs to someone. Judged once per object: anyone awake in sight sees it (standing
        /// falls, a shout), or nobody does (the owner may miss it later). A second seen theft in town brings Sergeant Moss;
        /// returns true when she has come.
        /// </summary>
        public bool JudgeTheft(Crpg.Unity.Exploration.Searchable thing)
        {
            var worldObject = thing.GetComponent<Crpg.Unity.Exploration.WorldObject>();
            var owner = worldObject?.Owner;
            if (owner == null || Party == null)
            {
                return false;
            }

            var record = Party.WorldObjects.For(worldObject.ObjectId);
            if (record.Stolen)
            {
                return false;
            }

            record.Stolen = true;
            thing.Interactable.Owned = false;
            var registry = ContentSource.Registry;
            var settings = Crpg.Game.Theft.TheftRules.Settings(registry);
            // GG-3: seen only if someone notices by the rules: they can see the spot (the senses), and a small thing
            // slips past them unless they beat the thief's Palm an Object check.
            var thief = SelectedMember ?? Party.Members.FirstOrDefault();
            var bulk = thing.Pile.Items.Sum(i => i.Item.BulkValue.Tenths * System.Math.Max(1, i.Quantity));
            var director = Crpg.Unity.Exploration.WatchDirector.Instance;
            var witness = director != null
                ? director.TheftWitness(thing.transform.position, settings.WitnessRadius, Mover?.Leader?.transform, thief?.Character.GetStatistic(Crpg.Game.Sneaking.Crime.ThieveryId), bulk <= Crpg.Rules.Items.Bulk.Light.Tenths)
                : Crpg.Unity.World.TheftWatch.Witness(thing.transform.position, settings.WitnessRadius, Mover?.Leader?.transform);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var outcome = Crpg.Game.Theft.TheftRules.Steal(Party, owner, witness != null, scene, registry, thing.Pile.Items.Select(i => i.ItemId).ToList());
            LastTheft = outcome;
            if (witness != null)
            {
                var line = settings.SeenLines.Count == 0 ? "Thief!" : settings.SeenLines[UnityEngine.Random.Range(0, settings.SeenLines.Count)];
                FindAnyObjectByType<AmbientBarks>()?.SayToParty(witness, line);
                Say($"{witness.name} saw that.");
                // FF-2: the one who saw remembers it.
                var seenBy = Crpg.Unity.World.PeopleBook.Find(witness.name);
                if (seenBy != null)
                {
                    Party.People.Remember(seenBy.Id, "stole");
                }
            }

            // FF-2: a townsperson who owns what was taken remembers it once they notice (seen or not).
            var ownerPerson = Crpg.Unity.World.PeopleBook.All().FirstOrDefault(p => !string.IsNullOrEmpty(owner) && p.IndividualId == owner);
            if (ownerPerson != null && witness != null)
            {
                Party.People.Remember(ownerPerson.Id, "stole");
            }

            if (outcome.Confront)
            {
                CloseAll();
                FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>()?.StartConversation(TheftConfrontNode, "Sergeant Ada Moss");
                return true;
            }

            return false;
        }

        /// <summary>GG-3: how near (metres) the thief must stand to reach a purse or a lock.</summary>
        public const float CrimeReach = 2.2f;

        /// <summary>GG-3: the last crime's result (tests).</summary>
        public Crpg.Game.Sneaking.CrimeResult LastCrime { get; private set; }

        /// <summary>GG-3: tries a townsperson's purse (Steal). Caught: the DD-5 theft rules, as for anything seen taken.</summary>
        public void PickPocket(Crpg.Unity.World.NamedLife mark)
        {
            var leader = Mover?.Leader;
            if (leader == null || Vector3.Distance(leader.transform.position, mark.transform.position) > CrimeReach)
            {
                WalkBeside(mark.transform.position);
                _notes?.ShowText("Get close, unseen, then reach for the purse.", Time.unscaledTime, 3f);
                return;
            }

            var director = Crpg.Unity.Exploration.WatchDirector.Instance;
            var stealth = Crpg.Game.Sneaking.StealthRules.Settings(ContentSource.Registry);
            var theft = Crpg.Game.Theft.TheftRules.Settings(ContentSource.Registry);
            var onGuard = director != null && director.StateOf(mark) != Crpg.Game.Sneaking.AlertState.Unaware;
            var onlookers = director != null ? director.OnlookerDcs(mark.transform.position, theft.WitnessRadius, leader.transform, mark.transform) : new System.Collections.Generic.List<int>();
            var perception = Crpg.Game.Sneaking.StealthChecks.Flat(Crpg.Rules.Statistics.StandardStatistics.Perception, stealth.TownsfolkPerception);
            var roller = Crpg.Unity.Exploration.ExplorationController.Instance?.Roller ?? new Crpg.Rules.Dice.RandomDiceRoller();
            var result = Crpg.Game.Sneaking.Crime.Pickpocket(Party, SelectedMember, mark.Person.Id, perception, onlookers, onGuard, stealth, roller);
            LastCrime = result;
            Say(result.Text);
            if (result.Caught)
            {
                var line = stealth.CaughtPickpocketLines.Count == 0 ? "Thief!" : stealth.CaughtPickpocketLines[UnityEngine.Random.Range(0, stealth.CaughtPickpocketLines.Count)];
                FindAnyObjectByType<Crpg.Unity.World.AmbientBarks>()?.SayToParty(mark.transform, line);
                Party.People.Remember(mark.Person.Id, "stole");
                director?.WatcherOf(mark).Force(Crpg.Game.Sneaking.AlertState.Searching, Time.time, director.FeetAt(leader.transform.position));
                Caught(mark.Person.IndividualId ?? mark.Person.FactionId);
            }
        }

        /// <summary>GG-3: one Pick a Lock attempt on a barred home's door at night; open, it lets the party in.</summary>
        public void BreakIn(Interactable door, Crpg.Unity.World.HomeDoor home)
        {
            var leader = Mover?.Leader;
            if (leader == null || Vector3.Distance(leader.transform.position, door.transform.position) > CrimeReach + 1f)
            {
                WalkBeside(door.transform.position);
                return;
            }

            var registry = ContentSource.Registry;
            var stealth = Crpg.Game.Sneaking.StealthRules.Settings(registry);
            var exploration = Crpg.Unity.Exploration.ExplorationController.Instance?.Settings ?? new Crpg.Data.ExplorationSettingsData();
            var picker = Crpg.Game.Exploration.Locks.BestPicker(Party, new Crpg.Game.Exploration.LockState(stealth.HomeLockGrade), exploration);
            if (picker == null)
            {
                _notes?.ShowText("Nobody has thieves' tools to work the lock.", Time.unscaledTime, 3f);
                return;
            }

            var household = Crpg.Game.World.Touch.Settings(Party).Home(home.HomeId)?.Household ?? new System.Collections.Generic.List<string>();
            var perception = household.Count == 0 ? null : Crpg.Game.Sneaking.StealthChecks.Flat(Crpg.Rules.Statistics.StandardStatistics.Perception, stealth.TownsfolkPerception);
            var roller = Crpg.Unity.Exploration.ExplorationController.Instance?.Roller ?? new Crpg.Rules.Dice.RandomDiceRoller();
            var result = Crpg.Game.Sneaking.Crime.BreakIn(Party, picker, home.HomeId, perception, stealth, exploration, roller);
            LastCrime = result;
            Say(result.Text);
            if (result.Caught)
            {
                var line = stealth.WokenHouseholdLines.Count == 0 ? "Who's there?" : stealth.WokenHouseholdLines[UnityEngine.Random.Range(0, stealth.WokenHouseholdLines.Count)];
                _notes?.ShowText("From inside: \"" + line + "\"", Time.unscaledTime, 4f);
                foreach (var id in household)
                {
                    Party.People.Remember(id, "stole");
                }

                var owner = household.Select(id => PeopleRegistryPerson(id)).FirstOrDefault(p => p != null);
                Caught(owner?.IndividualId ?? owner?.FactionId);
            }
            else if (result.Done)
            {
                CloseAll();
                home.Use();
            }
        }

        private static Crpg.Data.PersonData PeopleRegistryPerson(string id) =>
            ContentSource.Registry.TryGet<Crpg.Data.PersonData>(id, out var person) ? person : null;

        /// <summary>GG-3: a crime someone caught: the DD-5 theft rules (standing; the sergeant for repeat offenders).</summary>
        private void Caught(string owner)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var outcome = Crpg.Game.Theft.TheftRules.Steal(Party, owner, true, scene, ContentSource.Registry);
            LastTheft = outcome;
            if (outcome.Confront)
            {
                CloseAll();
                FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>()?.StartConversation(TheftConfrontNode, "Sergeant Ada Moss");
            }
        }

        /// <summary>DD-5: the Yarn node where Sergeant Moss confronts the party.</summary>
        public const string TheftConfrontNode = "DD5_MossTheft";

        /// <summary>The last theft's outcome (for tests).</summary>
        public Crpg.Game.Theft.TheftOutcome LastTheft { get; private set; }

        /// <summary>DD-4: takes a pickup into the selected member's pack (or the stash when it's full) and removes it from the world.</summary>
        public void PickUp(Crpg.Unity.Exploration.Searchable thing)
        {
            var confronted = JudgeTheft(thing);
            var member = SelectedMember;
            var pickupSound = Crpg.Game.Audio.Foley.PickupCue(thing.Pile.Items.Select(i => i.ItemId), thing.Pile.Copper);
            var stashed = 0;
            var names = new System.Collections.Generic.List<string>();
            foreach (var item in thing.Pile.Items.ToList())
            {
                names.Add(item.Quantity > 1 ? $"{item.Item.Name} ×{item.Quantity}" : item.Item.Name);
                if (thing.Pile.TakeOrStash(item, member.Inventory, Party.Stash))
                {
                    stashed++;
                }
            }

            if (thing.Pile.Copper > 0)
            {
                names.Add(Purse.Format(thing.Pile.Copper));
                thing.Pile.TakeCoins(Party.Purse);
            }

            thing.MarkSearched();
            Crpg.Unity.Audio.AudioDirector.Play(pickupSound);
            thing.gameObject.SetActive(false);
            if (confronted)
            {
                RefreshAll();
                return;
            }

            Say(stashed > 0
                ? $"{member.Name} picks up {string.Join(", ", names)}. No room in the pack: it goes to the party stash."
                : $"{member.Name} picks up {string.Join(", ", names)}.");
            RefreshAll();
        }

        /// <summary>The interact key: searches the nearest unsearched thing within reach of the leader.</summary>
        private void SearchNearest()
        {
            var leader = Mover?.Leader;
            if (leader == null)
            {
                return;
            }

            var nearest = FindObjectsByType<Crpg.Unity.Exploration.Searchable>(FindObjectsSortMode.None)
                .Where(s => s.isActiveAndEnabled && FlatDistance(s.transform.position, leader.transform.position) <= Crpg.Unity.Exploration.Searchable.Reach * 1.5f)
                .OrderBy(s => s.Searched)
                .ThenBy(s => FlatDistance(s.transform.position, leader.transform.position))
                .FirstOrDefault();
            if (nearest != null)
            {
                OpenSearch(nearest);
            }
        }

        private void TickSearch()
        {
            if (_searchTarget == null)
            {
                return;
            }

            var leader = Mover?.Leader;
            if (leader == null || _searchTarget == null || !_searchTarget.isActiveAndEnabled || InCombat)
            {
                _searchTarget = null;
                return;
            }

            var distance = FlatDistance(leader.transform.position, _searchTarget.transform.position);
            if (distance <= Crpg.Unity.Exploration.Searchable.Reach)
            {
                leader.Agent.ResetPath();
                OpenSearch(_searchTarget);
            }
            else if (Time.unscaledTime - _searchStarted > 0.5f && !leader.IsMoving)
            {
                // The walk ended as near as the ground allows: search from there if it's close, or give up.
                var thing = _searchTarget;
                _searchTarget = null;
                if (distance <= Crpg.Unity.Exploration.Searchable.Reach * 2f)
                {
                    OpenSearch(thing);
                }
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        // ---- Z-1 (R5-7, D3): the mine gate with no companion ----

        /// <summary>The flag that says this party has had the going-in-alone warning.</summary>
        public const string MineAloneWarnedFlag = "flag.mine-alone-warned";

        /// <summary>True when the click on this exit was answered with the one-time warning instead of travelling.</summary>
        private bool WarnedAboutGoingAlone(Interactable exit)
        {
            // Test parties walk through gates in scripted runs; the warning is for a real game.
            if (GameSession.IsTestParty || exit.TargetScene != SceneNames.MineUpperWorkings || !ShouldWarnAboutGoingAlone(Party))
            {
                return false;
            }

            Party.Flags.Set(MineAloneWarnedFlag, true);
            var hint = ContentSource.Registry.OfType<Crpg.Data.HintData>().FirstOrDefault(h => h.Trigger == Crpg.Data.HintData.MineAlone);
            if (hint == null)
            {
                return false;
            }

            // Recorded as shown (so the Journal lists it), but shown even with hints turned off: it's a warning.
            Crpg.Unity.Settings.OptionsService.Hints.Fire(Crpg.Data.HintData.MineAlone);
            Crpg.Unity.Settings.OptionsService.Save();
            Hints.Show(hint);
            return true;
        }

        /// <summary>A hero with nobody else in the party, who hasn't been warned yet.</summary>
        public static bool ShouldWarnAboutGoingAlone(PartyState party) =>
            party != null && party.Members.Count <= 1 && party.Flags.IsDeclared(MineAloneWarnedFlag) && !party.Flags.GetBool(MineAloneWarnedFlag);

        private void ClickWorld(Vector2 screen)
        {
            // Any new click in the world replaces "walk over and talk".
            _talkTarget = null;
            if (viewCamera == null || !Crpg.Unity.World.WorldPick.Raycast(viewCamera.ScreenPointToRay(screen), out var hit, usablePastParty: true)) // H-15
            {
                return;
            }

            // DD-4: a pickup, or a container that isn't locked, is searched at once (a locked one opens the lock panel).
            var searchable = hit.collider.GetComponentInParent<Crpg.Unity.Exploration.Searchable>();
            if (searchable != null && !searchable.IsLocked)
            {
                Search(searchable);
                return;
            }

            // M7: locks, found traps and secret doors open the exploration panel.
            var target = hit.collider.GetComponentInParent<Crpg.Unity.Exploration.ExplorationTarget>();
            var exploration = Crpg.Unity.Exploration.ExplorationController.Instance;
            if (target != null && exploration != null)
            {
                var hidden = target as Crpg.Unity.Exploration.HiddenSpot;
                if (hidden == null || (hidden.Thing != null && hidden.Thing.Found))
                {
                    exploration.Select(target);
                    return;
                }
            }

            var interactable = hit.collider.GetComponentInParent<Interactable>();
            if (interactable == null)
            {
                // Z-4 (R5-21): a click on a building that can't be entered says so in one line.
                var place = Crpg.Unity.World.WorldPick.PlaceUnder(viewCamera.ScreenPointToRay(screen));
                if (place != null && !string.IsNullOrEmpty(place.ClosedText) && !Crpg.Unity.World.WorldPick.NearGround(hit.point))
                {
                    _doorNoteFrame = Time.frameCount;
                    _notes?.ShowText(place.ClosedText, Time.unscaledTime, 3f);
                }

                return;
            }

            if (interactable.Kind == InteractableKind.Stash)
            {
                OpenStash();
            }
            else if (interactable.Kind == InteractableKind.Camp)
            {
                OpenCamp();
            }
            else if (interactable.Kind == InteractableKind.Sign)
            {
                // Z-1 (R5-4): the words stay up a while, for reading without holding the pointer still.
                _notes?.ShowText(interactable.DisplayName + ": " + interactable.SignText, Time.unscaledTime, 8f);
            }
            else if (interactable.Kind == InteractableKind.Exit && Party != null && Crpg.Game.World.Comfort.DoorBarred(Party, interactable.TargetScene) is string barred)
            {
                // FF-5: the chapel is barred at night.
                _notes?.ShowText(barred, Time.unscaledTime, 4f);
            }
            else if (interactable.Kind == InteractableKind.Exit && Crpg.Unity.Session.TravelService.WhyNotLeave() is string cannotLeave)
            {
                // EE-1: no leaving in a fight, a conversation or a scene that's playing.
                _notes?.ShowText(cannotLeave, Time.unscaledTime, 3f);
            }
            else if (interactable.Kind == InteractableKind.Exit && Keyboard.current != null && Keyboard.current.shiftKey.isPressed)
            {
                // EE-1: shift-click on a way out opens the travel map instead.
                AreaMap.OpenTravel();
            }
            else if (interactable.Kind == InteractableKind.Exit && WarnedAboutGoingAlone(interactable))
            {
                // The warning is up; the next click goes in.
            }
            else if (interactable.Kind == InteractableKind.Exit)
            {
                CloseAll();
                // PT-2 (item 8): the hero walks to the way out and opens, climbs or walks through it, then the screen fades.
                Crpg.Unity.Session.SceneTransition.Leave(interactable.TargetScene, interactable.TargetSpawn, interactable.transform,
                    Crpg.Game.Travel.Passages.Resolve(Crpg.Game.Travel.PassageKind.Auto, interactable.DisplayName, interactable.name));
            }
            else if (interactable.Kind == InteractableKind.Walk)
            {
                Mover?.OrderMove(interactable.WalkTarget);
            }
            else if (interactable.Kind == InteractableKind.Talk && Crpg.Game.Sneaking.SneakMode.On && Party != null
                && interactable.GetComponentInParent<Crpg.Unity.World.NamedLife>() is Crpg.Unity.World.NamedLife mark && mark.Person != null)
            {
                // GG-3: while sneaking, a click on a townsperson tries their purse instead of talking.
                PickPocket(mark);
            }
            else if (interactable.Kind == InteractableKind.Talk && string.IsNullOrEmpty(interactable.YarnNode))
            {
                // P-1 (fix 5): someone with nothing to say: walk over beside them.
                WalkBeside(interactable.transform.position);
            }
            else if (interactable.Kind == InteractableKind.Talk)
            {
                Talk(interactable);
            }
            else if (interactable.Kind == InteractableKind.Search)
            {
                Search(interactable.GetComponent<Crpg.Unity.Exploration.Searchable>());
            }
            else if (interactable.Kind == InteractableKind.Door && Party != null && interactable.GetComponent<Crpg.Unity.World.HomeDoor>() is Crpg.Unity.World.HomeDoor room
                && !room.LeadsOut && Crpg.Game.World.Interiors.WhyShut(Party, room.HomeId) is string shutRoom)
            {
                // FF-14: a shop or hall out of hours, or a door locked for good (the manor's private rooms).
                WalkBeside(interactable.transform.position);
                _notes?.ShowText(shutRoom, Time.unscaledTime, 4f);
            }
            else if (interactable.Kind == InteractableKind.Door && Party != null && Crpg.Game.Sneaking.SneakMode.On && interactable.GetComponent<Crpg.Unity.World.HomeDoor>() is Crpg.Unity.World.HomeDoor barredHome
                && !barredHome.LeadsOut && Crpg.Game.World.Touch.HomeLocked(Party, barredHome.HomeId) != null)
            {
                // GG-3: while sneaking, a barred home's door is a lock to pick (the household asleep inside).
                BreakIn(interactable, barredHome);
            }
            else if (interactable.Kind == InteractableKind.Door && Party != null && interactable.GetComponent<Crpg.Unity.World.HomeDoor>() is Crpg.Unity.World.HomeDoor home
                && !home.LeadsOut && Crpg.Game.World.Touch.HomeLocked(Party, home.HomeId) is string locked)
            {
                // FF-6: homes are barred at night; a knock is answered by whoever's up (by their schedules).
                _notes?.ShowText(locked + " " + Crpg.Game.World.Touch.Knock(Party, home.HomeId), Time.unscaledTime, 5f);
            }
            else if (interactable.Kind == InteractableKind.Touch)
            {
                // FF-6: a seat, a lamp, a gate, the stray dog.
                WalkBeside(interactable.transform.position);
                if (Party != null && interactable.GetComponent<Crpg.Unity.World.ITouchable>()?.Use(Party) is string said && said.Length > 0)
                {
                    _notes?.ShowText(said, Time.unscaledTime, 4f);
                }
            }
            else if (interactable.Kind == InteractableKind.Door)
            {
                CloseAll();
                interactable.GetComponent<Crpg.Unity.World.HomeDoor>()?.Use();
            }
            else if (Party != null && Crpg.Game.World.Comfort.ShopClosed(Party, interactable.MerchantId) is string shut)
            {
                // FF-5: shops keep hours. FF-6: the bell over the door rings in the empty shop.
                _notes?.ShowText(Crpg.Game.World.Touch.RingBell(Party, interactable.MerchantId, interactable.DisplayName) + " " + shut, Time.unscaledTime, 4f);
            }
            else
            {
                if (Party != null && Crpg.Game.World.Comfort.Settings(Party.Registry).Hours(interactable.MerchantId) != null)
                {
                    // FF-6: a shop with a door has a bell over it, and someone calls from the back.
                    _notes?.ShowText(Crpg.Game.World.Touch.RingBell(Party, interactable.MerchantId, interactable.DisplayName), Time.unscaledTime, 3f);
                }

                OpenMerchant(interactable.DisplayName, interactable.StockItemIds, interactable.MerchantId);
            }
        }

        private void WalkBeside(Vector3 person)
        {
            var leader = Mover?.Leader;
            if (leader == null)
            {
                return;
            }

            var away = leader.transform.position - person;
            away.y = 0f;
            var spot = person + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * 1.4f;
            if (!Mover.OrderMove(spot))
            {
                OnMoveRefused(Vector2.zero);
            }
        }

        private bool IsOverUi(Vector2 screen)
        {
            var panel = _root?.panel;
            if (panel == null)
            {
                return false;
            }

            var position = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var picked = panel.Pick(position);
            return IsVisibleControl(picked, _root) || (Drag != null && Drag.IsDragging);
        }

        /// <summary>
        /// Z-1 (R5-2): only something the player can see takes a click. Layout boxes with nothing drawn in them (the
        /// right-hand column that holds the area box, the hints and the combat log) used to count as "over the UI", so
        /// world clicks on that side of the screen were thrown away. A picked element counts when it, or a box it sits
        /// in, draws something: a control, text, a background or a picture.
        /// </summary>
        internal static bool IsVisibleControl(VisualElement picked, VisualElement root)
        {
            for (var element = picked; element != null && element != root; element = element.parent)
            {
                if (element is Button || element is TextField || element is Toggle || element is Slider || element is Scroller || element is Image
                    || (element is TextElement text && !string.IsNullOrEmpty(text.text)))
                {
                    return true;
                }

                var style = element.resolvedStyle;
                if (style.backgroundColor.a > 0.02f || style.backgroundImage.texture != null || style.backgroundImage.sprite != null
                    || style.backgroundImage.vectorImage != null || style.backgroundImage.renderTexture != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsTyping()
        {
            var focused = _root?.panel?.focusController?.focusedElement as VisualElement;
            return focused != null && (focused is TextField || focused.GetFirstAncestorOfType<TextField>() != null);
        }
    }
}
