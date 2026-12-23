using FrooxEngine;
using HarmonyLib;
using Renderite.Shared;
using ResoniteModLoader;

namespace FrameButtonLayout;

public enum LeftButton { GameDefault, DpadDown, DpadLeft, DpadUp, DpadRight, Bumper }

public enum RightButton { GameDefault, A, B, X, Y, Bumper }

public class FrameButtonLayout : ResoniteMod
{
    public override string Name => "FrameButtonLayout";
    public override string Author => "Jaidendude";
    public override string Version => "1.1.0";
    public override string Link => "https://github.com/Jaidendude/FrameButtonLayout";

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<bool> Enabled = new("Enabled", "Use this button layout. Off = Resonite's own layout.", () => true);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<RightButton> RightJump = new("RightJump", "Right hand: jump (as well as the stick press)", () => RightButton.A);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<RightButton> RightSecondary = new("RightSecondary", "Right hand: tool secondary", () => RightButton.B);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<RightButton> RightDash = new("RightDash", "Right hand: dash (as well as the Menu button)", () => RightButton.Y);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<RightButton> RightContextMenu = new("RightContextMenu", "Right hand: context menu", () => RightButton.GameDefault);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<LeftButton> LeftJump = new("LeftJump", "Left hand: jump (as well as the stick press)", () => LeftButton.DpadDown);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<LeftButton> LeftSecondary = new("LeftSecondary", "Left hand: tool secondary", () => LeftButton.DpadLeft);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<LeftButton> LeftDash = new("LeftDash", "Left hand: dash (as well as the View button)", () => LeftButton.DpadUp);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<LeftButton> LeftContextMenu = new("LeftContextMenu", "Left hand: context menu", () => LeftButton.GameDefault);

    [AutoRegisterConfigKey]
    private static readonly ModConfigurationKey<bool> StickSecondary = new("StickSecondary", "Stick press also does tool secondary. While such a tool is held, the stick press then can't jump.", () => false);

    private static ModConfiguration? _config;

    public override void OnEngineInit()
    {
        _config = GetConfiguration();
        if (_config != null)
            _config.OnThisConfigurationChanged += _ => RefreshBindings();
        new Harmony("Jaidendude.FrameButtonLayout").PatchAll(typeof(FrameButtonLayout).Assembly);
        Msg("Steam Frame button layout ready.");
    }

    private static T Get<T>(ModConfigurationKey<T> key)
    {
        if (_config != null)
            return _config.GetValue(key)!;
        return key.TryComputeDefault(out object? value) ? (T)value! : default!;
    }

    // The game re-reads every binding on the next input update, so no restart is needed.
    private static void RefreshBindings()
    {
        var manager = Engine.Current?.WorldManager;
        if (manager == null)
            return;
        var worlds = new List<World>();
        manager.GetWorlds(worlds);
        foreach (World world in worlds)
            world.Input?.InvalidateBindings();
    }

    // The game uses the same four fields for both hands: A = down, B = right, X = left, Y = up.
    private static Digital? Button(FrameController c, ModConfigurationKey<LeftButton> left, ModConfigurationKey<RightButton> right)
    {
        if (!Get(Enabled))
            return null;
        if (c.Side == Chirality.Left)
            return Get(left) switch
            {
                LeftButton.DpadDown => c.Down_A_Click,
                LeftButton.DpadLeft => c.Left_X_Click,
                LeftButton.DpadUp => c.Up_Y_Click,
                LeftButton.DpadRight => c.Right_B_Click,
                LeftButton.Bumper => c.BumperClick,
                _ => null
            };
        return Get(right) switch
        {
            RightButton.A => c.Down_A_Click,
            RightButton.B => c.Right_B_Click,
            RightButton.X => c.Left_X_Click,
            RightButton.Y => c.Up_Y_Click,
            RightButton.Bumper => c.BumperClick,
            _ => null
        };
    }

    private static Digital? Jump(FrameController c) => Button(c, LeftJump, RightJump);
    private static Digital? Secondary(FrameController c) => Button(c, LeftSecondary, RightSecondary);
    private static Digital? Dash(FrameController c) => Button(c, LeftDash, RightDash);
    private static Digital? ContextMenu(FrameController c) => Button(c, LeftContextMenu, RightContextMenu);

    [HarmonyPatch(typeof(FrameController), nameof(FrameController.Bind))]
    internal static class BindPatch
    {
        private static readonly AccessTools.FieldRef<InputAction<bool>, List<InputBinding<bool>>> Bindings =
            AccessTools.FieldRefAccess<InputAction<bool>, List<InputBinding<bool>>>("_bindings");

        private static void Postfix(FrameController __instance, InputGroup group)
        {
            if (group.Side != __instance.Side || group is not InteractionHandlerInputs inputs)
                return;

            if (Secondary(__instance) is { } secondary)
            {
                if (!Get(StickSecondary))
                    RemoveOwn(inputs.Secondary, __instance);
                inputs.Secondary.AddBinding(secondary);
            }
            if (Dash(__instance) is { } dash)
                inputs.UserspaceToggle.AddBinding(dash);
            if (ContextMenu(__instance) is { } menu)
            {
                RemoveOwn(inputs.Menu, __instance);
                inputs.Menu.AddBinding(menu);
            }
        }

        // Only this controller's binding goes; keyboard, mouse and gamepad ones stay.
        private static void RemoveOwn(DigitalAction action, FrameController controller) =>
            Bindings(action).RemoveAll(b => ReferenceEquals(b.ImplicitDevice, controller));
    }

    // Jump is shared by both hands, so it is bound separately. The game's stick press stays.
    [HarmonyPatch(typeof(FrameController), nameof(FrameController.BindNodeActions))]
    internal static class JumpPatch
    {
        private static void Postfix(FrameController __instance, IInputNode node, string name)
        {
            if (name != "Jump" || Jump(__instance) is not { } button)
                return;

            IInputNode<bool> press = InputNode.Digital(__instance.Side, button.Name);
            if (node is AnyInput any)
            {
                any.Inputs.Add(press);
            }
            else if (node is LeftRightSelector<bool> selector)
            {
                IInputNode<bool>? stick = __instance.Side == Chirality.Left ? selector.Left : selector.Right;
                selector.SetNode(__instance.Side, stick == null ? press : InputNode.Any(stick, press));
            }
        }
    }

    // Keeps things that ask the controller directly for "secondary" or "menu" in step.
    [HarmonyPatch(typeof(FrameController), nameof(FrameController.ActionSecondary), MethodType.Getter)]
    internal static class SecondaryGetterPatch
    {
        private static void Postfix(FrameController __instance, ref Digital __result) =>
            __result = Secondary(__instance) ?? __result;
    }

    [HarmonyPatch(typeof(FrameController), nameof(FrameController.ActionMenu), MethodType.Getter)]
    internal static class MenuGetterPatch
    {
        private static void Postfix(FrameController __instance, ref Digital __result) =>
            __result = ContextMenu(__instance) ?? __result;
    }
}
