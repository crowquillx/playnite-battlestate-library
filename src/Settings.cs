using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Playnite.SDK;
using Playnite.SDK.Data;

namespace BattlestateLibrary
{
    public class BattlestateSettings : ObservableObject, ISettings
    {
        private readonly BattlestateLibraryPlugin plugin;
        private bool includeAll;
        private bool original;

        /// <summary>
        /// Off by default: the launcher lists every game it supports, not just owned ones.
        /// </summary>
        public bool IncludeAll
        {
            get => includeAll;
            set => SetValue(ref includeAll, value);
        }

        public BattlestateSettings()
        {
        }

        public BattlestateSettings(BattlestateLibraryPlugin plugin)
        {
            this.plugin = plugin;
            includeAll = plugin.LoadPluginSettings<BattlestateSettings>()?.IncludeAll ?? false;
        }

        public void BeginEdit() => original = IncludeAll;

        public void CancelEdit() => IncludeAll = original;

        public void EndEdit() => plugin.SavePluginSettings(this);

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }
    }

    public class BattlestateSettingsView : UserControl
    {
        public BattlestateSettingsView()
        {
            var check = new CheckBox
            {
                Content = "Also import launcher games that have never been installed on this PC",
                ToolTip = "The launcher lists every game it supports, so this can add games you do not own."
            };
            check.SetBinding(CheckBox.IsCheckedProperty, new Binding(nameof(BattlestateSettings.IncludeAll)));
            Content = new StackPanel { Margin = new Thickness(20), Children = { check } };
        }
    }
}
