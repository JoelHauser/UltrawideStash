using System;
using System.Reflection;
using BepInEx;
using SPTushonka.Reflection.Il2Cpp;
using BepInEx.Unity.IL2CPP;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace UltrawideStash.Client
{
    /// <summary>
    /// The game half of Ultrawide Stash: makes room on screen for the wider stash.
    ///
    /// ## What it does
    ///
    /// The server makes the stash grid wider (see the server half). This half widens the
    /// panels that draw it, so the grid fits without a sideways scrollbar:
    ///
    /// <list type="bullet">
    ///   <item>the character screen (<see cref="StashWiden"/>), measured afterwards and
    ///   the result sent to the server (<see cref="StashMeasure"/>,
    ///   <see cref="MeasurementFile"/>);</item>
    ///   <item>the scav, mail and hideout transfers and the trader screen
    ///   (<see cref="ScreenWiden"/>);</item>
    ///   <item>the flea market's add-offer window (<see cref="OfferWindowWiden"/>).</item>
    /// </list>
    ///
    /// At launch it tells the server this game's screen (<see cref="ServerLink"/>) and
    /// applies the stash sizes the server answers with (<see cref="ClientTemplates"/>).
    /// In raid it widens nothing and puts the inventory screen back as it was.
    ///
    /// The DLL is still called <c>UltrawideStash.Probe.dll</c>: this half only measured
    /// when it was first written, and the file name is kept so updates replace it.
    ///
    /// ## Why nothing here references Assembly-CSharp
    ///
    /// See <see cref="GameTypes"/>. The short version: the assembly in Managed is not
    /// the one the game runs, so every game member is resolved by its patched name at
    /// runtime and the plugin builds against any install.
    /// </summary>
    [BepInPlugin(PluginGuid, "Ultrawide Stash", PluginVersion)]
    public class ClientPlugin : BasePlugin
    {
        /// <summary>Set when the plugin could not start: its runner then does nothing.</summary>
        internal static bool Disabled;

        /// <summary>The loaded plugin, for its runner to call into.</summary>
        internal static ClientPlugin Instance;

        /// <summary>Shared with the server half so the two read as one mod.</summary>
        public const string PluginGuid = "com.mybutthasarash.ultrawidestash";

        /// <summary>Must match the csproj's Version.</summary>
        public const string PluginVersion = "2.0.2";

        /// <summary>
        /// Every line this plugin writes is prefixed, so one grep finds the whole
        /// report in a log full of other mods.
        /// </summary>
        private const string Tag = "[UltrawideStash] ";

        private static ManualLogSource _log;

        /// <summary>For UltrawideStashPatch's messages (SPT 5: ModulePatch).</summary>
        internal static ManualLogSource PatchLog => _log;

        /// <summary>
        /// The panel whose grid we are still waiting on, and how many frames we have
        /// waited. <c>SimpleStashPanel.Show</c> returns before the GridViews exist,
        /// so the postfix cannot measure directly.
        /// </summary>
        private static MonoBehaviour _pending;

        /// <summary>
        /// Whether to take the slack out of the gear side and give it to the stash.
        ///
        /// On by default: the mod is called Ultrawide Stash and nobody installs it hoping
        /// it does nothing. Off is not merely inert either: the panel stays vanilla, the
        /// measurement says 10 columns, and the server keeps the stash at 10.
        ///
        /// Setting it false puts the screen back on the next open.
        /// </summary>
        private ConfigEntry<bool> _widen;

        /// <summary>
        /// What each of the two gear panels keeps, in canvas px. See
        /// <see cref="StashWiden.DefaultReservePerPanel"/> for why 620.
        /// </summary>
        private ConfigEntry<float> _reserve;

        /// <summary>
        /// Whether the scav loot transfer and the mail transfer screens get a wider
        /// stash panel too. See <see cref="ScreenWiden"/>.
        /// </summary>
        private ConfigEntry<bool> _widenTransfers;

        public override void Load()
        {

            // IL2CPP: BasePlugin is not a MonoBehaviour, so Unity callbacks run on an injected component.
            Il2CppInjection.RegisterAll(typeof(ClientPlugin).Assembly, Log);
            Instance = this;
            AddComponent<ClientPluginRunner>();
            _log = Log;

            // No apostrophes in these keys. BepInEx writes them into an ini and the
            // parser does not survive one.
            _widen = Config.Bind(
                "Layout",
                "WidenStashPanel",
                true,
                "Narrow the gear side of the inventory screen and give the width to the "
                + "stash panel. This is what the mod is for; set it false to leave the "
                + "screen alone.");

            _reserve = Config.Bind(
                "Layout",
                "GearPanelReserve",
                StashWiden.DefaultReservePerPanel,
                "Canvas px each gear panel keeps when the stash is widened. The game's "
                + "own 16:9 layout gives them about 600. Below 520 the character doll "
                + "starts to clip.");

            _widenTransfers = Config.Bind(
                "Layout",
                "WidenTransferScreens",
                true,
                "Also widen the stash panel on the scav loot transfer after a raid, on the "
                + "screen for receiving items from mail, and on the hideout screen for putting "
                + "items into an area, on the trader screen, and in the flea market's add-offer "
                + "window. It grows into the empty space "
                + "beside the screen and stays clear of the buttons along the bottom.");

            if (_widen.Value) StashMeasure.Widen = _reserve.Value;

            ScreenWiden.Enabled = _widenTransfers.Value;

            GameTypes.Resolve();

            // This player's screen, to the server this game plays on, before the game
            // asks it for the stash -- see ServerLink. A plugin that cannot find the
            // game's UI widens nothing, so it says so.
            Say("this game's screen is " + ServerLink.Screen(Screen.width, Screen.height) + "; "
                + ServerLink.Hello(Screen.width, Screen.height, _widen.Value && GameTypes.Ready, _reserve.Value));

            // The sizes that hello came back with, onto the game's own templates as soon as
            // it has loaded them -- not left to the items response alone. See ClientTemplates.
            Say(ClientTemplates.Install(new Harmony(PluginGuid + ".templates"), Say));

            if (!GameTypes.Ready)
            {
                Say("the stash panel cannot be widened -- " + GameTypes.Failure
                    + ". The game's UI names have moved; nothing else is affected.");
                return;
            }

            try
            {
                new AfterStashShowPatch(GameTypes.SimpleStashPanelShow).Enable();

                Say(_widen.Value
                    ? "ready. The stash panel is widened when it opens."
                    : "ready, but WidenStashPanel is false, so the stash panel keeps its "
                      + "vanilla width and the stash stays 10 columns wide. Set it to true "
                      + "for a wider stash.");
            }
            catch (Exception e)
            {
                Say("could not patch SimpleStashPanel.Show -- " + e.Message);
            }

            PatchTraderScreen();
            PatchAddOfferWindow();

            // Separate from the patch above so that losing it costs only the no-crate
            // raid case, not the whole plugin.
            if (GameTypes.ItemsPanelShow == null || GameTypes.ItemsPanelShowInRaid < 0)
            {
                Say("ItemsPanel.Show not found -- a widened screen is only put back in raid "
                    + "when a crate or the Nearby Items panel opens.");
                return;
            }

            try
            {
                new BeforeItemsShowPatch(GameTypes.ItemsPanelShow).Enable();
            }
            catch (Exception e)
            {
                Say("could not patch ItemsPanel.Show -- " + e.Message);
            }
        }

        /// <summary>
        /// Lay the trader screen out as it opens, before its first frame.
        ///
        /// The stash panel on it is only shown once the trader's goods have loaded,
        /// which on a first visit is after the screen is already up; widening from
        /// that Show alone let the player watch the stash grow and the deal column
        /// slide. Losing this patch costs only that; the stash panel's own Show still
        /// widens it.
        /// </summary>
        private void PatchTraderScreen()
        {
            try
            {
                var type = AccessTools.TypeByName("EFT.UI.TraderDealScreen");
                MethodInfo show = null;

                if (type != null)
                {
                    foreach (var m in AccessTools.GetDeclaredMethods(type))
                    {
                        // 1.3.5 added two parameters (9 now); the overload is the one taking the trader.
                        if (m.Name == "Show" && System.Linq.Enumerable.Any(m.GetParameters(), p => p.Name == "trader")) show = m;
                    }
                }

                _traderStashPanel = type != null ? Il2CppFields.Field(type, "_stashPanel") : null;

                if (show == null || _traderStashPanel == null)
                {
                    Say("TraderDealScreen.Show not found -- the trader screen widens when its stash appears.");
                    return;
                }

                new AfterTraderShowPatch(show).Enable();
            }
            catch (Exception e)
            {
                Say("could not patch TraderDealScreen.Show -- " + e.Message);
            }
        }

        private static FieldInfo _traderStashPanel;

        /// <summary>
        /// The flea market's add-offer window draws the stash in a grid of its own and
        /// cut a wide one off. Widened as it opens (<see cref="OfferWindowWiden"/>),
        /// checked a few frames later.
        /// </summary>
        private void PatchAddOfferWindow()
        {
            try
            {
                var type = AccessTools.TypeByName("EFT.UI.Ragfair.AddOfferWindow");
                MethodInfo show = null;

                if (type != null)
                {
                    foreach (var m in AccessTools.GetDeclaredMethods(type))
                    {
                        if (m.Name == "Show" && m.GetParameters().Length == 7) show = m;
                    }
                }

                if (show == null) return;

                new AfterAddOfferShowPatch(show).Enable();
            }
            catch (Exception e)
            {
                Say("could not patch AddOfferWindow.Show -- " + e.Message);
            }
        }

        private static MonoBehaviour _offerWindow;

        private static int _offerFrames;

        /// <summary>
        /// <c>AddOfferWindow.Show(inventoryController, lootItems, ...)</c>: the stash is
        /// <c>lootItems[0]</c>, and its first grid is the one drawn.
        /// </summary>
        private static void AfterAddOfferShow(MonoBehaviour __instance, object[] __args)
        {
            try
            {
                var items = __args != null && __args.Length > 1 ? __args[1].TryCast<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.InventoryLogic.CompoundItem>>() : null;
                var stash = items != null && items.Length > 0 ? items[0] : null;
                var said = OfferWindowWiden.Apply(__instance, GameTypes.FirstGridWidth(stash));

                if (said != null) Say(said);
            }
            catch (Exception e)
            {
                Say("flea add offer window: could not widen it -- " + e.Message);
            }

            _offerWindow = __instance;
            _offerFrames = 0;
        }

        private static FieldInfo _offerGridView;

        /// <summary>
        /// <c>TraderDealScreen.Show(trader, profile, stashController, ...)</c>: the
        /// stash's width comes off <c>stashController.Inventory.Stash</c>.
        /// </summary>
        private static void AfterTraderShow(MonoBehaviour __instance, object[] __args)
        {
            try
            {
                var panel = _traderStashPanel.GetValue(__instance)?.TryCast<MonoBehaviour>();

                if (panel == null || __args == null || __args.Length < 3) return;

                var inventory = OwnStash.Member(__args[2], "Inventory");
                var columns = GameTypes.FirstGridWidth(OwnStash.Member(inventory, "Stash"));

                if (columns <= 0) return;

                ScreenWiden.Begin(panel, StashScreen.Trader, __instance, columns, Say);
            }
            catch (Exception e)
            {
                Say("trader: could not lay the screen out on open -- " + e.Message);
            }
        }

        /// <summary>
        /// Runs as the inventory screen opens, in the menu or in raid.
        ///
        /// ## Why this has to put the screen back rather than just not widen it
        ///
        /// The inventory screen is built once and kept. Widen it at the hideout stash
        /// and the same narrowed gear side and wide right-hand panel come up when Tab
        /// is pressed in raid, where the right-hand panel holds crates, bodies and
        /// Loot In Vicinity's Nearby Items instead of the stash. None of those are
        /// the stash, and the mod has no business changing them.
        /// </summary>
        private static void BeforeItemsShow(MonoBehaviour __instance, object[] __args)
        {
            if (!GameTypes.InRaid(__args, GameTypes.ItemsPanelShowInRaid)) return;

            // The scav loot transfer shows its own ItemsPanel with inRaid true, back in
            // the menu after the raid. It is not the character screen and not a raid.
            Component screen;
            if (ScreenWiden.Identify(__instance, out screen) == StashScreen.ScavTransfer) return;

            _pending = null;

            var said = StashWiden.Restore();

            if (said != null) Say(said);
        }

        private static bool _staleWorldSaid;

        /// <summary>
        /// Whether a <c>SimpleStashPanel.Show</c> is a raid's. The player's own stash never
        /// is, whatever the game world says: one left over from the last raid used to keep
        /// the character screen at 16:9 afterwards (Forge issue #6).
        /// </summary>
        private static bool StashShownInRaid(object[] args)
        {
            if (!GameTypes.InRaid(args, GameTypes.SimpleStashPanelShowInRaid)) return false;

            if (!OwnStash.IsShown(args)) return true;

            if (!_staleWorldSaid)
            {
                _staleWorldSaid = true;
                Say("the game still has a raid world loaded, but this is your own stash, so it is widened.");
            }

            return false;
        }

        /// <summary>
        /// Runs when the stash panel is shown.
        ///
        /// <c>__instance</c> is typed as <c>MonoBehaviour</c> rather than the panel's
        /// own type deliberately: it is a genuine supertype (SimpleStashPanel ->
        /// UIInputNode -> InputNode -> InputNodeAbstract -> SerializedMonoBehaviour ->
        /// MonoBehaviour), which Harmony accepts, and it keeps Assembly-CSharp out of
        /// the compile.
        ///
        /// The measurement is deferred because <c>Show</c> has not built the grids
        /// yet when it returns.
        ///
        /// In raid this panel draws a crate, or Loot In Vicinity's Nearby Items, not
        /// the stash: nothing is widened and nothing is measured. A measurement taken
        /// there would describe a raid screen and be handed to the server as though it
        /// were the stash.
        /// </summary>
        private static void AfterStashShow(MonoBehaviour __instance, object[] __args)
        {
            // Which screen first, because the scav loot transfer passes inRaid true
            // and would otherwise be taken for a crate.
            Component screen;
            var kind = ScreenWiden.Identify(__instance, out screen);

            switch (kind)
            {
                case StashScreen.ScavTransfer:
                case StashScreen.MailTransfer:
                case StashScreen.HideoutTransfer:
                case StashScreen.Trader:
                    // The trader screen is a menu screen and passes inRaid false; the
                    // check is only so nothing here could ever run on a raid screen.
                    if (kind == StashScreen.Trader && StashShownInRaid(__args)) return;

                    ScreenWiden.Begin(
                        __instance,
                        kind,
                        screen,
                        GameTypes.FirstGridWidth(__args != null && __args.Length > 0 ? __args[0] : null),
                        Say);
                    return;

                // Prestige or the in-raid transit screen.
                // Nothing to widen, and measuring one of them would hand the server
                // a panel that is not the character screen's.
                case StashScreen.Other:
                    return;
            }

            if (StashShownInRaid(__args))
            {
                _pending = null;

                var said = StashWiden.Restore();

                if (said != null) Say(said);

                return;
            }

            // Resize here, in Show, so the panel is already its full width on the
            // first frame the player sees. Deferring this to Update costs one frame
            // at the vanilla width and the stash visibly snaps wider on every open.
            //
            // The grid's width comes off the stash item Show was handed, so the panel
            // can stop at it rather than leave empty panel beside a narrower grid.
            StashMeasure.WidenNow(
                __instance,
                GameTypes.FirstGridWidth(__args != null && __args.Length > 0 ? __args[0] : null),
                Say);

            _pending = __instance;
            _framesWaited = 0;
        }

        /// <summary>
        /// After the game's own Update, coroutines and animations: put back any widened
        /// transfer or trader screen something else has reset, before it is drawn.
        /// </summary>
        internal void PluginLateUpdate()
        {
            // Another mod may rewrite the inventory layout a few frames after it opens
            // (UIScale does, from a coroutine). Coroutines resume after every Update, so
            // checking from Update let one frame be drawn at that mod's narrow layout --
            // a visible jutter on every open. From LateUpdate the widening is back on
            // before the frame is drawn.
            var rewatched = StashWiden.Watch();

            if (rewatched != null) Say(rewatched);

            ScreenWiden.Guard(Say);
        }

        /// <summary>
        /// The few frames of follow-up after a screen opens: the transfer and trader
        /// screens' re-plans, the add-offer window's check, the character screen's watch
        /// and its measurement once the grid exists. Cheap: a handful of null checks on
        /// every frame nothing is opening.
        /// </summary>
        internal void PluginUpdate()
        {
            ScreenWiden.Tick(Say);

            if (_offerWindow != null && ++_offerFrames >= 5)
            {
                try
                {
                    if (_offerGridView == null) _offerGridView = Il2CppFields.Field(_offerWindow.GetType(), "_gridView");

                    var said = OfferWindowWiden.Check(
                        _offerWindow,
                        _offerGridView != null ? _offerGridView.GetValue(_offerWindow)?.TryCast<Component>() : null);

                    if (said != null) Say(said);
                }
                catch (Exception e)
                {
                    Say("flea add offer window: could not check it -- " + e.Message);
                }

                _offerWindow = null;
            }

            if (_pending == null) return;

            // Gone before we measured -- the player closed the screen immediately.
            if (!_pending)
            {
                _pending = null;
                return;
            }

            if (StashMeasure.Report(_pending, Say))
            {
                _pending = null;
                return;
            }

            _framesWaited++;

            // The grid is built over a handful of frames. Two seconds at 60fps is
            // generous; past that something is wrong and polling forever is not the
            // answer.
            if (_framesWaited > 120)
            {
                Say("gave up waiting for the stash grid to appear after 120 frames.");
                _pending = null;
            }
        }

        private static int _framesWaited;

        /// <summary><see cref="Say"/>, for the rest of the plugin.</summary>
        internal static void Note(string message) => Say(message);

        /// <summary>
        /// Write one multi-line block, prefixing every line so it survives being
        /// read in a log alongside everything else.
        /// </summary>
        private static void Say(string message)
        {
            if (_log == null) return;

            foreach (var line in message.Split('\n'))
            {
                _log.LogInfo(Tag + line.TrimEnd('\r'));
            }
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class AfterStashShowPatch : UltrawideStashTargetPatch
        {
            internal AfterStashShowPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(MonoBehaviour __instance, object[] __args) => AfterStashShow(__instance, __args);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class BeforeItemsShowPatch : UltrawideStashTargetPatch
        {
            internal BeforeItemsShowPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPrefix]
            private static void Prefix(MonoBehaviour __instance, object[] __args) => BeforeItemsShow(__instance, __args);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class AfterTraderShowPatch : UltrawideStashTargetPatch
        {
            internal AfterTraderShowPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(MonoBehaviour __instance, object[] __args) => AfterTraderShow(__instance, __args);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class AfterAddOfferShowPatch : UltrawideStashTargetPatch
        {
            internal AfterAddOfferShowPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(MonoBehaviour __instance, object[] __args) => AfterAddOfferShow(__instance, __args);
        }
    }

    /// <summary>Runs the plugin's Unity callbacks (BasePlugin itself is not a MonoBehaviour on IL2CPP).</summary>
    public class ClientPluginRunner : UnityEngine.MonoBehaviour
    {
        public ClientPluginRunner(System.IntPtr pointer) : base(pointer) { }

        private void Update()
        {
            if (ClientPlugin.Disabled || ClientPlugin.Instance == null) return;
            ClientPlugin.Instance.PluginUpdate();
        }

        private void LateUpdate()
        {
            if (ClientPlugin.Disabled || ClientPlugin.Instance == null) return;
            ClientPlugin.Instance.PluginLateUpdate();
        }
    }
}
