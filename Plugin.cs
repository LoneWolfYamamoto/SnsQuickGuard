// SnsQuickGuard: Sword & Shield - pressing the guard button during an attack cancels the attack
// and starts a fresh guard (guard start action) at once, so Offensive Guard timing can be used mid-combo.
// The weapon's action FSM file is not touched. Only the main player's current action is changed by calling
// the game's own "do action" function, the same function the game uses to change actions.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Actions;
using SharpPluginLoader.Core.Configuration;
using SharpPluginLoader.Core.Entities;
using SharpPluginLoader.Core.IO;

namespace SnsQuickGuard
{
    public class Config : IConfig
    {
        public string Name { get; set; } = "SnsQuickGuard";
        // SharpPluginLoader's config-format field. This is not the mod version.
        public string Version { get; set; } = "1";
        public bool Enabled { get; set; } = true;
        // Controller buttons that mean "guard" (names from SharpPluginLoader's Button: R2, R1, L1, ...).
        public List<string> GuardButtons { get; set; } = new() { "R2" };
        // Keyboard keys that mean "guard" (names from SharpPluginLoader's Key: LeftShift, LeftControl, ...). Empty = none.
        public List<string> GuardKeys { get; set; } = new();
        // Mouse buttons that mean "guard": Left, Right, Middle, XButton1 (back), XButton2 (forward).
        // Read with the Windows function GetAsyncKeyState, only while the game window is in front.
        public List<string> GuardMouseButtons { get; set; } = new() { "XButton2" };
        // The guard start action, "set:id". "auto" = find it by name in the action lists (name containing Guard and Start).
        public string GuardAction { get; set; } = "auto";
        // Actions that can be cancelled into guard, "set:id" or "set:first-last".
        // Ground actions of Sword & Shield (action numbers of the weapon's action list, set 3).
        // Left out: guard itself (75 GUARD_START, 76 GUARD, 78 GUARD_WALK), drawn-weapon slinger and burst shot (44-52, 135-137),
        //   jumping/aerial moves (92, 93, 99-101, 103-106, 123), wall run (96), sliding (111-121), clutch/mounted rush (129-132).
        // Included non-attack actions: 5, 7, 12 (drawing), 18-22, 94, 95 (rolls), 25-28 (landing), 34 ATTACK_RECOIL (bounced),
        //   35-40 DAMAGE_GUARD_* / DAMAGE_SGUARD_* (pushed back while guarding), 77 GUARD_END,
        //   98, 102, 107, 133, 134 (landings after attacks), 124 DASH_JUMP_ATTACK_NEUTRAL.
        // The slinger and burst-shot actions are added at runtime by CancelFromSlinger / CancelAfterBurstShot below.
        public List<string> CancelActions { get; set; } = new() { "3:5", "3:7", "3:12", "3:18-22", "3:25-28", "3:34-40", "3:70-74", "3:77", "3:79-91", "3:94-95", "3:98", "3:102", "3:107", "3:110", "3:124-128", "3:133-134" };
        // Version of the defaults above. A config file with an older value gets the new CancelActions.
        // (0 when the file has no such entry, as in the files written by the earliest versions.)
        public int DefaultsVersion { get; set; }
        public const int CurrentDefaults = 6;
        // When every guard input is let go during one of ReleaseFrom (guard start, guard, guard end, guard walk),
        // start ReleaseAction (the idle stance), so the shield-lowering motion (about 0.27 s) is skipped.
        public bool ReleaseToIdle { get; set; } = true;
        public List<string> ReleaseFrom { get; set; } = new() { "3:75-78" };
        public string ReleaseAction { get; set; } = "3:0";
        // When the guard is let go during the guard start motion, let that motion play to its end first, as in the
        // unmodded game (a short tap keeps the guard up for the whole guard start, about 0.6 s), and skip only the
        // shield-lowering motion that follows. false = cut the guard start at once.
        public bool ReleaseWaitGuardStart { get; set; } = true;
        // The game can replace the idle request with its own shield-lowering request in the same frame. The request
        // is sent again on up to this many frames until the idle stance has really started.
        public int ReleaseRetryFrames { get; set; } = 4;
        // Actions during which a release is noted but not acted on yet: they play to their end as in the unmodded
        // game, and the guard / shield-lowering motion that the game starts after them is then cut.
        // Default: 3:35-40, being pushed back by a guarded hit (DAMAGE_GUARD_* / DAMAGE_SGUARD_*).
        public List<string> ReleaseAfter { get; set; } = new() { "3:35-40" };
        // Also allow the cancel during the drawn-weapon slinger actions (aiming, aimed walk, shots, aim end):
        // 3:44-51 and 3:135-137. 3:52 SLINGER_WP_ON_AIM_FALL (aiming in the air) is never included.
        public bool CancelFromSlinger { get; set; } = false;
        // Also allow the cancel after a burst shot has been fired: during the burst-shot motion (3:46 / 3:47)
        // once BurstShotGuardDelay seconds have passed since it started, and during the follow-up
        // 3:123 DASH_JUMP_ATTACK when it comes straight after 3:46 / 3:47.
        public bool CancelAfterBurstShot { get; set; } = false;
        // Seconds (real time, not game frames) from the start of the burst-shot motion (3:46 / 3:47) before CancelAfterBurstShot lets it be cancelled,
        // so that an early guard press does not stop the shot itself.
        public float BurstShotGuardDelay { get; set; } = 0.3f;
        // Write every Sword & Shield action (set:id and name) and every cancel to the SharpPluginLoader log.
        public bool LogActions { get; set; } = false;
    }

    public class Plugin : IPlugin
    {
        public const string PluginVersion = "1.1.2";
        public string Name => "SnsQuickGuard";
        public string Author => "LoneWolfYamamoto";

        // Drawn-weapon slinger actions of Sword & Shield (set 3), used when CancelFromSlinger is on.
        // 44 SLINGER_WP_ON_AIM, 45 SLINGER_WP_ON_AIM_FROM_SHOT, 46 SLINGER_WP_ON_SHOT, 47 SLINGER_WP_ON_SHOT_RELOAD,
        // 48 SLINGER_WP_ON_AIM_END, 49 SLINGER_WP_ON_AIM_WALK, 50 SLINGER_WP_ON_AIM_WALK_END, 51 SLINGER_WP_ON_SHOT_LOWER,
        // 135 WP_ON_SLINGER_CHANGE_TO_NORMAL, 136 SLINGER_WP_ON_AIM_FROM_NORMAL, 137 WP_ON_EX_SLINGER_AIM_END.
        // 52 SLINGER_WP_ON_AIM_FALL is an aerial action and is left out, like the other aerial actions.
        private static readonly HashSet<(int, int)> SlingerActions = new()
        {
            (3, 44), (3, 45), (3, 46), (3, 47), (3, 48), (3, 49), (3, 50), (3, 51), (3, 135), (3, 136), (3, 137),
        };
        // Burst-shot motions and the jump attack that follows them.
        private static readonly (int, int) BurstShot = (3, 46), BurstShotReload = (3, 47), BurstJump = (3, 123);

        private Config _config;
        private readonly HashSet<(int, int)> _cancel = new();
        private readonly HashSet<(int, int)> _releaseFrom = new();
        private readonly HashSet<(int, int)> _releaseWait = new();   // ReleaseAfter: played to the end, then released
        private bool _waiting;               // a release is waiting for the guard start / push-back to end
        private (int, int) _waitKey;         // the action being waited on
        private long _waitStart;             // Stopwatch timestamp when that wait began
        private (int, int)? _releaseAction;
        private bool _wasHeld;               // some guard input was held on the last frame
        // Release in progress: set on the release edge, cleared once the idle stance has started, when the guard is
        // pressed or held again, when another action takes over, or after the retries / the wait run out.
        private bool _releasePending;
        private int _releaseRequests;        // idle requests sent for this release
        private long _releaseStart;          // Stopwatch timestamp of the release edge
        private int _releaseFrames;          // frames since the release edge (for the log)
        private const double ReleaseMaxWaitSeconds = 3.0; // safety limit for waiting on the guard start motion (it ends after about 0.6 s)
        // The shield-lowering motion the game starts after a release. A release stays in progress during it even
        // when ReleaseFrom is edited not to contain it, because that is the motion the release has to cut.
        private static readonly (int, int) GuardEnd = (3, 77);
        private int _set1Count = -1;         // size of action set 1 at the last name search (it differs between hub and field)
        private readonly List<Button> _buttons = new();
        private readonly List<Key> _keys = new();
        private readonly List<int> _mouse = new();          // Windows virtual-key codes
        private readonly HashSet<int> _mouseWasDown = new();

        // Burst-shot tracking (main player only), updated in OnPlayerAction.
        private bool _burstChain;            // the current action is 3:46 / 3:47, or 3:123 that came straight after them
        private long _burstStart;            // Stopwatch timestamp when 3:46 / 3:47 started
        private int _errors;                 // number of unexpected errors written to the log (capped)

        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        private static readonly Dictionary<string, int> MouseCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Left"] = 0x01, ["Right"] = 0x02, ["Middle"] = 0x04, ["XButton1"] = 0x05, ["XButton2"] = 0x06,
        };

        private static bool GameInFront()
        {
            var w = GetForegroundWindow();
            if (w == IntPtr.Zero) return false;
            GetWindowThreadProcessId(w, out var pid);
            return pid == (uint)Environment.ProcessId;
        }

        // True only on the frame the button goes down (like Input.IsPressed).
        private bool MousePressed()
        {
            if (_mouse.Count == 0) return false;
            bool front = GameInFront();
            bool any = false;
            foreach (var code in _mouse)
            {
                bool down = front && (GetAsyncKeyState(code) & 0x8000) != 0;
                if (down && !_mouseWasDown.Contains(code)) any = true;
                if (down) _mouseWasDown.Add(code); else _mouseWasDown.Remove(code);
            }
            return any;
        }
        private (int, int)? _guard;          // resolved guard start action
        private bool _guardFixed;            // given in the config, not searched
        private bool _searched;              // searched for the current weapon
        private int _retries, _waitFrames;
        private readonly Dictionary<(int, int), string> _names = new();

        public PluginData Initialize() => new PluginData();

        // Writes an unexpected error to the log, at most a few times, so a per-frame error cannot flood it.
        private void Error(string where, Exception e)
        {
            if (_errors >= 5) return;
            _errors++;
            try { Log.Warn($"[SnsQuickGuard] error in {where}: {e.GetType().Name}: {e.Message}{(_errors == 5 ? " (further errors are not logged)" : "")}"); } catch { }
        }

        public void OnImGuiFreeRender() => EmbeddedModMenu.EmbeddedMenu.Draw();

        public void OnUnload() => EmbeddedModMenu.EmbeddedMenu.Detach();

        public void OnLoad()
        {
            EmbeddedModMenu.EmbeddedMenu.Attach(this);
            try
            {
                _config = ConfigManager.GetConfig<Config>(this);
                if (_config.DefaultsVersion < Config.CurrentDefaults)
                {
                    Log.Info($"[SnsQuickGuard] config from an older version: CancelActions replaced with the new defaults");
                    _config.CancelActions = new Config().CancelActions;
                    _config.DefaultsVersion = Config.CurrentDefaults;
                }
                ConfigManager.SaveConfig<Config>(this); // writes the file with defaults on first run
            }
            catch (Exception e)
            {
                Log.Warn($"[SnsQuickGuard] could not read the config, using defaults: {e.Message}");
                _config = new Config();
            }

            try
            {
                ParseActions(_config.CancelActions, _cancel, "CancelActions");
                ParseActions(_config.ReleaseFrom, _releaseFrom, "ReleaseFrom");
                ParseActions(_config.ReleaseAfter, _releaseWait, "ReleaseAfter");
                _releaseAction = null; _wasHeld = false; _releasePending = false;
                _burstChain = false; _errors = 0;
                {
                    // The game's DoAction does not check the action set, so a set outside 0-3 could crash the game.
                    var p = (_config.ReleaseAction ?? "").Split(':');
                    if (p.Length == 2 && int.TryParse(p[0], out var set) && int.TryParse(p[1], out var id) && set >= 0 && set <= 3 && id >= 0) _releaseAction = (set, id);
                    else if (_config.ReleaseToIdle) Log.Warn($"[SnsQuickGuard] bad ReleaseAction '{_config.ReleaseAction}' (expected set:id with set 0-3), release does nothing");
                }

                _buttons.Clear();
                foreach (var s in _config.GuardButtons ?? new List<string>())
                    if (Enum.TryParse<Button>(s ?? "", true, out var b)) _buttons.Add(b);
                    else Log.Warn($"[SnsQuickGuard] unknown button in GuardButtons: {s}");
                _keys.Clear();
                foreach (var s in _config.GuardKeys ?? new List<string>())
                    if (Enum.TryParse<Key>(s ?? "", true, out var k)) _keys.Add(k);
                    else Log.Warn($"[SnsQuickGuard] unknown key in GuardKeys: {s}");
                _mouse.Clear(); _mouseWasDown.Clear();
                foreach (var s in _config.GuardMouseButtons ?? new List<string>())
                    if (s != null && MouseCodes.TryGetValue(s, out var c)) _mouse.Add(c);
                    else Log.Warn($"[SnsQuickGuard] unknown mouse button in GuardMouseButtons: {s}");

                _guard = null; _guardFixed = false; _searched = false;
                var g = (_config.GuardAction ?? "auto").Trim();
                if (!g.Equals("auto", StringComparison.OrdinalIgnoreCase))
                {
                    var p = g.Split(':');
                    if (p.Length == 2 && int.TryParse(p[0], out var set) && int.TryParse(p[1], out var id) && set >= 0 && set <= 3 && id >= 0) { _guard = (set, id); _guardFixed = true; }
                    else Log.Warn($"[SnsQuickGuard] bad GuardAction '{g}' (expected set:id with set 0-3), searching by name instead");
                }

                Log.Info($"[SnsQuickGuard] {PluginVersion} loaded: enabled={_config.Enabled}, buttons={string.Join(",", _buttons)}, keys={string.Join(",", _keys)}, mouse={string.Join(",", _config.GuardMouseButtons ?? new List<string>())}, guard action={(_guardFixed ? $"{_guard.Value.Item1}:{_guard.Value.Item2}" : "auto")}, cancel actions={_cancel.Count}, from slinger={_config.CancelFromSlinger}, after burst shot={_config.CancelAfterBurstShot} (delay {_config.BurstShotGuardDelay:0.###} s), release to idle={_config.ReleaseToIdle} ({_releaseFrom.Count} actions -> {_config.ReleaseAction}, wait guard start={_config.ReleaseWaitGuardStart}, retry frames={_config.ReleaseRetryFrames}, after {_releaseWait.Count} actions), log actions={_config.LogActions}");
            }
            catch (Exception e)
            {
                // Should not happen; leave the plugin switched off rather than half set up.
                Log.Warn($"[SnsQuickGuard] could not apply the config, the plugin does nothing: {e.Message}");
                _config = null;
            }
        }

        private static void ParseActions(List<string> src, HashSet<(int, int)> dst, string what)
        {
            dst.Clear();
            foreach (var s in src ?? new List<string>())
            {
                var p = (s ?? "").Split(':');
                if (p.Length != 2 || !int.TryParse(p[0], out var set)) { Log.Warn($"[SnsQuickGuard] ignored a bad entry in {what}: {s}"); continue; }
                var r = p[1].Split('-');
                if (r.Length == 1 && int.TryParse(r[0], out var one)) dst.Add((set, one));
                else if (r.Length == 2 && int.TryParse(r[0], out var a) && int.TryParse(r[1], out var b) && a >= 0 && a <= b && b - a <= 4000)
                    for (int i = a; i <= b; i++) dst.Add((set, i));
                else Log.Warn($"[SnsQuickGuard] ignored a bad entry in {what}: {s}");
            }
        }

        private static bool IsMainPlayer(Player player)
        {
            try
            {
                var main = Player.MainPlayer;
                return main != null && player != null && main.Instance == player.Instance;
            }
            catch { return false; }
        }

        private static bool IsSns(Player p)
        {
            try { return p != null && p.CurrentWeaponType == WeaponType.SwordAndShield; } catch { return false; }
        }

        // True when the action may be cancelled into guard right now: CancelActions, plus the actions
        // added by CancelFromSlinger and CancelAfterBurstShot.
        private bool CanCancel((int, int) key)
        {
            if (_cancel.Contains(key)) return true;
            if (_config.CancelFromSlinger && SlingerActions.Contains(key)) return true;
            if (_config.CancelAfterBurstShot && _burstChain)
            {
                if (key == BurstJump) return true;
                if (key == BurstShot || key == BurstShotReload)
                {
                    double seconds = (Stopwatch.GetTimestamp() - _burstStart) / (double)Stopwatch.Frequency;
                    return seconds >= Math.Max(0f, _config.BurstShotGuardDelay);
                }
            }
            return false;
        }

        // Reads the action names of sets 1 to 3 and picks the guard start action by name.
        // namesOnly: only read the names again (used when set 1 changes between hub and field); the guard start
        // action and the set-3 listing are left as they are.
        private void Search(Player player, bool namesOnly = false)
        {
            if (!_searched) { _retries = 0; _waitFrames = 0; }
            _searched = true;
            _names.Clear();
            ActionController ac;
            try { ac = player.ActionController; } catch { return; }
            if (ac == null) return;
            var guards = new List<(int set, int id, string name)>();
            _set1Count = -1;
            for (int set = 1; set <= 3; set++)
            {
                ActionList list;
                try { list = ac.GetActionList(set); } catch (Exception e) { Log.Warn($"[SnsQuickGuard] set {set}: {e.Message}"); continue; }
                if (set == 1) _set1Count = list.Count;
                if (list.Actions == IntPtr.Zero || list.Count <= 0 || list.Count > 4000)
                {
                    if (_config.LogActions) Log.Info($"[SnsQuickGuard] set {set}: no list (count {list.Count})");
                    continue;
                }
                int named = 0;
                for (int id = 0; id < list.Count; id++)
                {
                    string name = null;
                    try { var a = list[id]; if (a != null && a.Instance != IntPtr.Zero) name = a.Name; } catch { }
                    if (string.IsNullOrEmpty(name)) continue;
                    named++;
                    _names[(set, id)] = name;
                    if (Regex.IsMatch(name, "guard", RegexOptions.IgnoreCase)) guards.Add((set, id, name));
                }
                if (_config.LogActions) Log.Info($"[SnsQuickGuard] set {set}: {list.Count} actions, {named} with names");
            }
            if (namesOnly) return;
            if (_config.LogActions)
            {
                foreach (var g in guards) Log.Info($"[SnsQuickGuard] guard-like action {g.set}:{g.id} {g.name}");
                foreach (var kv in _names.Where(k => k.Key.Item1 == 3).OrderBy(k => k.Key.Item2))
                {
                    string mark = _cancel.Contains(kv.Key) ? " (cancel)"
                        : _config.CancelFromSlinger && SlingerActions.Contains(kv.Key) ? " (cancel: slinger)"
                        : _config.CancelAfterBurstShot && (kv.Key == BurstShot || kv.Key == BurstShotReload || kv.Key == BurstJump) ? " (cancel: after burst shot)"
                        : "";
                    Log.Info($"[SnsQuickGuard] list 3:{kv.Key.Item2} {kv.Value}{mark}");
                }
            }
            if (_guardFixed) return;

            // Prefer a name with both Guard and Start, weapon set (3) first, then common set (1).
            var pick = guards
                .Where(g => Regex.IsMatch(g.name, "start", RegexOptions.IgnoreCase))
                .OrderBy(g => g.set == 3 ? 0 : g.set == 1 ? 1 : 2)
                .ThenBy(g => g.id)
                .Select(g => ((int, int)?)(g.set, g.id))
                .FirstOrDefault();
            _guard = pick;
            if (_guard.HasValue)
                Log.Info($"[SnsQuickGuard] guard start action = {_guard.Value.Item1}:{_guard.Value.Item2} ({_names[_guard.Value]})");
            else
                Log.Warn("[SnsQuickGuard] guard start action not found by name. Set GuardAction in SnsQuickGuard.json (for example \"3:75\").");
        }

        private string NameOf(int set, int id) => _names.TryGetValue((set, id), out var n) ? n : "?";

        public void OnPlayerAction(Player player, ref ActionInfo action)
        {
            try
            {
                if (_config == null || !IsMainPlayer(player) || !IsSns(player)) return;
                var key = (action.ActionSet, action.ActionId);
                if (key == BurstShot || key == BurstShotReload)
                {
                    _burstChain = true;
                    _burstStart = Stopwatch.GetTimestamp();
                }
                else if (key != BurstJump || !_burstChain)
                {
                    // 3:123 keeps the chain only when it comes straight after 3:46 / 3:47.
                    _burstChain = false;
                }
                if (_config.LogActions) Log.Info($"[SnsQuickGuard] action {action.ActionSet}:{action.ActionId} {NameOf(action.ActionSet, action.ActionId)}");
            }
            catch (Exception e) { Error("OnPlayerAction", e); }
        }

        // SharpPluginLoader 2.0's ActionController.DoAction(int, int) writes the two numbers as floats
        // (conv.r4 / stind.r4) into the ActionInfo it passes to the game, so the game gets a huge set number
        // and crashes. Here the same game function is called with a proper int ActionInfo.
        // The function address is the one SharpPluginLoader found ("ActionController:DoAction").
        private static IntPtr _doActionPtr;
        private static bool _doActionLooked;

        private static IntPtr DoActionPointer()
        {
            if (_doActionLooked) return _doActionPtr;
            _doActionLooked = true;
            try
            {
                var f = typeof(ActionController).GetField("DoActionFunc", BindingFlags.NonPublic | BindingFlags.Static);
                var nf = f?.GetValue(null);
                var p = nf?.GetType().GetProperty("NativePointer", BindingFlags.Public | BindingFlags.Instance);
                _doActionPtr = p != null ? (IntPtr)p.GetValue(nf) : IntPtr.Zero;
            }
            catch (Exception e) { Log.Warn($"[SnsQuickGuard] could not find the game's DoAction: {e.Message}"); _doActionPtr = IntPtr.Zero; }
            if (_doActionPtr == IntPtr.Zero) Log.Warn("[SnsQuickGuard] the game's DoAction was not found; the plugin will not change actions");
            else Log.Info($"[SnsQuickGuard] game DoAction at 0x{_doActionPtr.ToInt64():X}");
            return _doActionPtr;
        }

        // Asks the game to start an action. Returns true when the game stored the request. That only means
        // "queued": while an action is running, the game keeps one request for the next action, and a later request
        // in the same frame (for example the game's own) replaces it.
        private static unsafe bool StartAction(ActionController ac, int set, int id)
        {
            var fn = DoActionPointer();
            if (fn == IntPtr.Zero || ac == null || ac.Instance == IntPtr.Zero) return false;
            // The game's DoAction trusts the set number and only checks the id against the list, so check both here.
            if (set < 0 || set > 3 || id < 0) return false;
            var list = ac.GetActionList(set);
            if (list.Actions == IntPtr.Zero || id >= list.Count || list[id] == null) return false;
            var info = new ActionInfo(set, id);
            byte r = ((delegate* unmanaged<IntPtr, ActionInfo*, byte>)fn)(ac.Instance, &info);
            return r != 0;
        }

        private bool GuardPressed()
        {
            bool pressed = MousePressed(); // always called, so the button state stays up to date
            foreach (var b in _buttons) if (Input.IsPressed(b)) pressed = true;
            foreach (var k in _keys) if (Input.IsPressed(k)) pressed = true;
            return pressed;
        }

        // Some guard input is held now. Call after GuardPressed (it updates the mouse state).
        private bool GuardHeld()
        {
            if (_mouseWasDown.Count > 0) return true;
            foreach (var b in _buttons) if (Input.IsDown(b)) return true;
            foreach (var k in _keys) if (Input.IsDown(k)) return true;
            return false;
        }

        public void OnUpdate(float deltaTime)
        {
            EmbeddedModMenu.EmbeddedMenu.Update();
            try { Update(); }
            catch (Exception e) { Error("OnUpdate", e); }
        }

        private void Update()
        {
            if (_config == null || !_config.Enabled) return;
            Player main;
            try { main = Player.MainPlayer; } catch { return; }
            if (main == null || !IsSns(main)) return;
            if (!_searched) Search(main);
            else if (!_guard.HasValue && _retries < 5 && ++_waitFrames > 600)
            {
                // the action lists may not be ready right after loading; try again a few times
                _waitFrames = 0; _retries++;
                Search(main);
            }
            else if (_config.LogActions)
            {
                // Set 1 is a different list in the hub and in the field. The search on quest enter / leave can run
                // before the stage changes, so read the names again when the list size changes (names are for the log only).
                try
                {
                    var ac1 = main.ActionController;
                    if (ac1 != null && ac1.GetActionList(1).Count != _set1Count) Search(main, namesOnly: true);
                }
                catch { }
            }

            bool pressed, held, released;
            try
            {
                pressed = GuardPressed();
                held = GuardHeld();
                // A mouse button reads as up while the game window is not in front; do not take that as a release.
                released = _wasHeld && !held && (_mouse.Count == 0 || GameInFront());
                if (released || held || GameInFront() || _mouse.Count == 0) _wasHeld = held;
            }
            catch { return; }
            if (held && _releasePending) ClearRelease(pressed ? "guard pressed again" : "guard held again");
            if (!pressed && !released && !_releasePending) return;

            ActionController ac;
            ActionInfo cur;
            try
            {
                ac = main.ActionController;
                if (ac == null) return;
                cur = ac.CurrentAction;
            }
            catch { return; }
            var key = (cur.ActionSet, cur.ActionId);

            if (released)
            {
                if (_config.ReleaseToIdle && _releaseAction.HasValue && (_releaseFrom.Contains(key) || _releaseWait.Contains(key)) && key != _releaseAction.Value)
                {
                    _releasePending = true; _releaseRequests = 0; _releaseFrames = 0; _releaseStart = Stopwatch.GetTimestamp(); _waiting = false;
                    if (_config.LogActions) Log.Info($"[SnsQuickGuard] release from {cur.ActionSet}:{cur.ActionId} {NameOf(cur.ActionSet, cur.ActionId)}");
                    StepRelease(ac);
                }
                return;
            }

            if (!pressed)
            {
                StepRelease(ac);
                return;
            }

            if (!_guard.HasValue || key == _guard.Value || !CanCancel(key)) return;

            try
            {
                if (!StartAction(ac, _guard.Value.Item1, _guard.Value.Item2)) return;
                if (_config.LogActions) Log.Info($"[SnsQuickGuard] guard from {cur.ActionSet}:{cur.ActionId} {NameOf(cur.ActionSet, cur.ActionId)}");
            }
            catch (Exception e)
            {
                Log.Warn($"[SnsQuickGuard] DoAction failed: {e.Message}");
            }
        }

        private void ClearRelease(string why)
        {
            if (!_releasePending) return;
            _releasePending = false;
            if (_config != null && _config.LogActions) Log.Info($"[SnsQuickGuard] release stopped after {_releaseFrames} frames: {why}");
        }

        // One frame of a release in progress. The idle request is sent from here, and sent again on the next frames
        // while the game has replaced it, until the idle stance is the current action.
        private void StepRelease(ActionController ac)
        {
            if (!_releasePending) return;
            if (!_config.ReleaseToIdle || !_releaseAction.HasValue) { _releasePending = false; return; }
            ActionInfo cur, next;
            try { cur = ac.CurrentAction; next = ac.NextAction; }
            catch (Exception e) { _releasePending = false; Error("release", e); return; }
            var key = (cur.ActionSet, cur.ActionId);
            var target = _releaseAction.Value;
            bool nextEmpty = next.ActionSet < 0 || next.ActionId < 0;
            var nextKey = (next.ActionSet, next.ActionId);

            if (key == target)
            {
                _releasePending = false;
                if (_config.LogActions) Log.Info($"[SnsQuickGuard] release applied after {_releaseFrames} frames ({_releaseRequests} requests)");
                return;
            }
            if (!_releaseFrom.Contains(key) && key != GuardEnd && !_releaseWait.Contains(key))
            {
                // Another action took over (a dodge, a hit, or the idle stance already turned into walking).
                ClearRelease($"left the guard motions after {_releaseRequests} requests, now {cur.ActionSet}:{cur.ActionId} {NameOf(cur.ActionSet, cur.ActionId)}");
                return;
            }
            _releaseFrames++;
            bool waitStart = _config.ReleaseWaitGuardStart && _guard.HasValue && key == _guard.Value;
            if (waitStart || _releaseWait.Contains(key))
            {
                // Let the guard start motion, or the push-back of a guarded hit, end as it does in the unmodded game;
                // nothing is requested meanwhile. The game then goes on to the guard / shield-lowering motion, and that is cut.
                // The wait limit is measured from the start of this waiting action, and the requests start afresh after it.
                if (!_waiting || key != _waitKey) { _waiting = true; _waitKey = key; _waitStart = Stopwatch.GetTimestamp(); }
                _releaseRequests = 0;
                double waited = (Stopwatch.GetTimestamp() - _waitStart) / (double)Stopwatch.Frequency;
                if (waited > ReleaseMaxWaitSeconds) ClearRelease(waitStart ? "guard start did not end" : "guard push-back did not end");
                return;
            }
            _waiting = false;
            if (!nextEmpty && nextKey == target) return; // our request is still queued; it starts on the game's next update
            if (!nextEmpty && nextKey != GuardEnd)
            {
                // Something else (the game or another plugin) has already asked for an action this frame; do not replace it.
                ClearRelease($"another action is queued: {next.ActionSet}:{next.ActionId} {NameOf(next.ActionSet, next.ActionId)}");
                return;
            }
            // ReleaseRetryFrames counts the requests after the first one, so at least 2 are sent
            // (the first is often replaced by the game's own shield-lowering request in the same frame).
            if (_releaseRequests >= 1 + Math.Clamp(_config.ReleaseRetryFrames, 0, 600))
            {
                ClearRelease($"gave up, still {cur.ActionSet}:{cur.ActionId} {NameOf(cur.ActionSet, cur.ActionId)}");
                return;
            }
            try
            {
                // A refused request is simply counted; the retries above decide when to give up.
                _releaseRequests++;
                StartAction(ac, target.Item1, target.Item2);
            }
            catch (Exception e) { _releasePending = false; Log.Warn($"[SnsQuickGuard] DoAction (release) failed: {e.Message}"); }
        }

        public void OnWeaponChange(Player player, WeaponType weaponType, int weaponId)
        {
            try
            {
                if (IsMainPlayer(player)) { _searched = false; _burstChain = false; _releasePending = false; } // action lists change with the weapon
            }
            catch (Exception e) { Error("OnWeaponChange", e); }
        }

        public void OnQuestEnter(int questId) { _searched = false; _burstChain = false; _releasePending = false; }
        public void OnQuestLeave(int questId) { _searched = false; _burstChain = false; _releasePending = false; }
    }
}
