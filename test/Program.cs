using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

// Offline check: loads the real game files, applies the mod's patches, and lists what each action is bound to.
static class Start
{
    static int Main(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("Usage: LayoutTest <FrameButtonLayout.dll> <Resonite folder>"); return 2; }
        string g = args[1].TrimEnd('\\', '/') + @"\";
        AssemblyLoadContext.Default.Resolving += (ctx, n) =>
        {
            foreach (string d in new[] { g, g + @"Libraries\", g + @"rml_libs\" })
                if (File.Exists(d + n.Name + ".dll")) return ctx.LoadFromAssemblyPath(d + n.Name + ".dll");
            return null;
        };
        return Checks.Run(Path.GetFullPath(args[0]));
    }
}

static class Checks
{
    static int fails;
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Run(string modPath)
    {
        var L = Make(Renderite.Shared.Chirality.Left);
        var R = Make(Renderite.Shared.Chirality.Right);
        Console.WriteLine("-- Before the mod");
        Dump(L); Dump(R);
        var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(modPath);
        new HarmonyLib.Harmony("test").PatchAll(mod);
        Console.WriteLine("-- With the mod");
        Check(L, "Secondary", "Left_X_Click"); Check(R, "Secondary", "Right_B_Click");
        Check(L, "UserspaceToggle", "ViewMenuClick,Up_Y_Click"); Check(R, "UserspaceToggle", "ViewMenuClick,Up_Y_Click");
        Check(L, "Menu", "Right_B_Click"); Check(R, "Menu", "Left_X_Click");
        foreach (var c in new[] { L, R })
        {
            var any = new FrooxEngine.AnyInput(); c.BindNodeActions(null, any, "Jump");
            Same(c.Side + " Jump (normal)", Names(any), "ThumbstickClick,Down_A_Click");
            var sel = new FrooxEngine.LeftRightSelector<bool>(); c.BindNodeActions(null, sel, "Jump");
            Same(c.Side + " Jump (flying)", Names(c.Side == Renderite.Shared.Chirality.Left ? sel.Left : sel.Right), "ThumbstickClick,Down_A_Click");
            var al = new FrooxEngine.LeftRightSelector<bool>(); c.BindNodeActions(null, al, "Align");
            Same(c.Side + " Align untouched", Names(c.Side == Renderite.Shared.Chirality.Left ? al.Left : al.Right), "ThumbstickClick");
        }
        Same("Left ActionSecondary", L.ActionSecondary.Name, "Left_X_Click"); Same("Right ActionSecondary", R.ActionSecondary.Name, "Right_B_Click");
        Same("Left ActionMenu", L.ActionMenu.Name, "Right_B_Click"); Same("Right ActionMenu", R.ActionMenu.Name, "Left_X_Click");
        // A keyboard-style binding on the same action must survive.
        var inp = new FrooxEngine.InteractionHandlerInputs(R.Side);
        inp.Secondary.AddBinding(new FrooxEngine.AnyInput()); R.Bind(inp);
        Same("Other devices' secondary kept", inp.Secondary.BindingCount.ToString(), "2");
        // Raw buttons still report themselves.
        R.ApplyState(new Renderite.Shared.FrameControllerState { down_A_Click = true }, 0.01f);
        Same("Raw A only", $"{R.Down_A_Click.Held}/{R.Right_B_Click.Held}/{R.ThumbstickClick.Held}/{R.Up_Y_Click.Held}", "True/False/False/False");
        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }

    static FrooxEngine.FrameController Make(Renderite.Shared.Chirality side)
    {
        var c = new FrooxEngine.FrameController();
        typeof(FrooxEngine.InputInterface).GetMethod("InitDeviceFields", All).Invoke(null, new object[] { c });
        c.Side = side;
        return c;
    }

    static string Bound(FrooxEngine.FrameController c, string action)
    {
        var inp = new FrooxEngine.InteractionHandlerInputs(c.Side); c.Bind(inp);
        var a = inp.TryGetAction<bool>(action);
        var list = (List<FrooxEngine.InputBinding<bool>>)typeof(FrooxEngine.InputAction<bool>).GetField("_bindings", All).GetValue(a);
        return string.Join(",", list.Select(b => Names(b.Node)));
    }

    static string Names(FrooxEngine.IInputNode n)
    {
        if (n is FrooxEngine.AnyInput any) return string.Join(",", any.Inputs.Select(Names));
        for (var t = n.GetType(); t != null; t = t.BaseType)
            foreach (var f in t.GetFields(All | BindingFlags.DeclaredOnly))
            {
                var v = f.GetValue(n);
                if (v is string s) return s;
                if (v is FrooxEngine.ControllerProperty p) return p.Name;
            }
        return n.GetType().Name;
    }

    static void Dump(FrooxEngine.FrameController c) =>
        Console.WriteLine($"{c.Side}: Secondary={Bound(c, "Secondary")} Dash={Bound(c, "UserspaceToggle")} Menu={Bound(c, "Menu")}");
    static void Check(FrooxEngine.FrameController c, string action, string want) => Same($"{c.Side} {action}", Bound(c, action), want);
    static void Same(string what, string got, string want)
    {
        bool ok = got == want; if (!ok) fails++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}: {got}{(ok ? "" : "  wanted " + want)}");
    }
}
