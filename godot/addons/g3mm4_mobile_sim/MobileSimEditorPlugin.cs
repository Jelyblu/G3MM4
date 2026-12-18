#if TOOLS
using Godot;

namespace G3MM4.Addons.MobileSim
{
    /// <summary>
    /// Registers the MobileSim autoload and the Project > Tools toggle. The toggle is a per-developer
    /// file in user:// (<see cref="MobileSimSettings"/>), not a project setting: project.godot is
    /// shared through git, and one developer testing the phone keyboard should not turn it on for
    /// everyone else's runs.
    /// </summary>
    [Tool]
    public partial class MobileSimEditorPlugin : EditorPlugin
    {
        private const string AutoloadName = "MobileSim";
        private const string AutoloadPath = "res://addons/g3mm4_mobile_sim/MobileSim.tscn";
        private const string MenuName = "G3MM4: Simulador móvil";
        private const int EnabledItem = 0;

        private PopupMenu _menu;

        public override void _EnablePlugin() => AddAutoloadSingleton(AutoloadName, AutoloadPath);

        public override void _DisablePlugin() => RemoveAutoloadSingleton(AutoloadName);

        public override void _EnterTree()
        {
            _menu = new PopupMenu();
            _menu.AddCheckItem("Activar al ejecutar el juego", EnabledItem);
            _menu.SetItemChecked(_menu.GetItemIndex(EnabledItem), MobileSimSettings.IsEnabled());
            _menu.IdPressed += OnMenuIdPressed;
            AddToolSubmenuItem(MenuName, _menu);
        }

        public override void _ExitTree()
        {
            RemoveToolMenuItem(MenuName);
            if (_menu != null && IsInstanceValid(_menu))
            {
                _menu.IdPressed -= OnMenuIdPressed;
                _menu.QueueFree();
            }
            _menu = null;
        }

        private void OnMenuIdPressed(long id)
        {
            if (id != EnabledItem) return;
            bool enabled = !MobileSimSettings.IsEnabled();
            if (!MobileSimSettings.SetEnabled(enabled)) return;
            _menu.SetItemChecked(_menu.GetItemIndex(EnabledItem), enabled);
            EditorInterface.Singleton.GetEditorToaster().PushToast(enabled
                ? "Simulador móvil activado: la próxima ejecución tendrá teclado en pantalla y ratón como dedo."
                : "Simulador móvil desactivado.");
        }
    }
}
#endif
