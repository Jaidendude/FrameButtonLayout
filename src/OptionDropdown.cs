using Elements.Core;
using FrooxEngine;
using FrooxEngine.UIX;
using HarmonyLib;
using ResoniteModLoader;

namespace FrameButtonLayout;

// Turns the << >> selector into a dropdown, only for this mod's own button settings.
[HarmonyPatch(typeof(EnumMemberEditor), "BuildUI")]
internal static class OptionDropdown
{
    private const string ListName = "FrameButtonLayout Options";
    private const float Gap = 4f;

    // Where the setting's label ends and its value begins on the settings page.
    private const float ValueColumn = 0.71f;

    private static void Postfix(EnumMemberEditor __instance, RelayRef<IField> ____target, SyncRef<Button> ____button, UIBuilder ui)
    {
        try
        {
            IField? field = ____target.Target;
            Button? current = ____button.Target;
            if (field == null || current == null)
                return;
            if (field.ValueType != typeof(LeftButton) && field.ValueType != typeof(RightButton))
                return;

            // The settings page keeps the value on the row itself, so this is the whole row.
            Slot? row = field.FindNearestParent<Slot>();
            Slot selector = current.Slot.Parent;
            if (row?.Parent == null || selector == null)
                return;

            ui.NestInto(selector);
            Button arrow = ui.Button((LocaleString)"▼");
            ui.NestOut();

            foreach (Slot child in selector.Children)
                if (child != current.Slot && child != arrow.Slot)
                    child.ActiveSelf = false;

            Slot? list = null;
            void Toggle(IButton button, ButtonEventData data) => row.RunSynchronously(() =>
            {
                bool wasOpen = list is { IsRemoved: false };
                CloseLists(row.Parent);
                list = wasOpen ? null : OpenList(__instance, field.ValueType, row);
            });
            current.LocalPressed += Toggle;
            arrow.LocalPressed += Toggle;
        }
        catch (Exception e)
        {
            ResoniteMod.Warn($"Couldn't add the dropdown, keeping the normal selector: {e}");
        }
    }

    private static Slot OpenList(EnumMemberEditor editor, Type type, Slot row)
    {
        string[] names = Enum.GetNames(type);
        string? selected = editor.GetMemberValue()?.ToString();
        float height = row.GetComponent<LayoutElement>()?.MinHeight.Value ?? 24f;

        // Rows normally share one order value; number them so the list can sit straight after its row.
        Slot page = row.Parent;
        List<Slot> rows = page.Children.ToList();
        for (int i = 0; i < rows.Count; i++)
            rows[i].OrderOffset = i * 2;

        var ui = new UIBuilder(page);
        RadiantUI_Constants.SetupDefaultStyle(ui);
        ui.Style.TextAutoSizeMax = height;
        ui.Style.MinHeight = ui.Style.PreferredHeight = names.Length * (height + Gap) - Gap;
        Slot list = ui.Empty(ListName);
        list.OrderOffset = row.OrderOffset + 1;
        list.PersistentSelf = false;

        ui.NestInto(list);
        ui.Style.MinHeight = ui.Style.PreferredHeight = -1f;
        Slot column = ui.Empty("Column");
        column.GetComponent<RectTransform>().AnchorMin.Value = new float2(ValueColumn, 0f);
        ui.NestInto(column);
        ui.VerticalLayout(Gap, 0f, null, true, false);
        ui.Style.MinHeight = height;

        foreach (string name in names)
        {
            colorX? tint = name == selected ? RadiantUI_Constants.Sub.CYAN : RadiantUI_Constants.BUTTON_COLOR;
            Button option = ui.Button((LocaleString)name, in tint);
            option.RequireLockInToPress.Value = true; // so dragging still scrolls the page
            object value = Enum.Parse(type, name);
            option.LocalPressed += (_, _) => row.RunSynchronously(() =>
            {
                if (!editor.IsRemoved)
                    editor.SetMemberValue(value);
                if (!list.IsRemoved)
                    list.Destroy();
            });
        }
        return list;
    }

    private static void CloseLists(Slot page)
    {
        foreach (Slot child in page.Children.ToList())
            if (child.Name == ListName)
                child.Destroy();
    }
}
