global using DependencyObject = Avalonia.AvaloniaObject;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace DynamicIsland
{
    // =====================================================================
    //  Kleine WPF-Gegenstücke, damit die übertragene Oberfläche nahezu unverändert bleibt.
    // =====================================================================

    public static class VisualTreeHelper
    {
        public static AvaloniaObject GetParent(AvaloniaObject d) => (d as Visual)?.GetVisualParent();
        public static int GetChildrenCount(AvaloniaObject d) => (d as Visual)?.GetVisualChildren().Count() ?? 0;
        public static AvaloniaObject GetChild(AvaloniaObject d, int i) => (d as Visual)?.GetVisualChildren().ElementAtOrDefault(i);
    }

    public static class LogicalTreeHelper
    {
        public static AvaloniaObject GetParent(AvaloniaObject d) => (d as ILogical)?.LogicalParent as AvaloniaObject;

        public static IEnumerable<object> GetChildren(AvaloniaObject d)
        {
            if (d is ILogical l)
                foreach (var c in l.LogicalChildren.ToList()) yield return c;
        }
    }

    /// <summary>Passwortfeld wie in WPF (Password, PasswordChanged).</summary>
    public class PasswordBox : TextBox
    {
        protected override Type StyleKeyOverride => typeof(TextBox);
        public event EventHandler<Avalonia.Interactivity.RoutedEventArgs> PasswordChanged;

        public PasswordBox()
        {
            PasswordChar = '•';
            TextChanged += (s, e) => PasswordChanged?.Invoke(this, new Avalonia.Interactivity.RoutedEventArgs());
        }

        public string Password
        {
            get => Text ?? "";
            set => Text = value;
        }
    }

    // ---- Funk-Schalter (Windows.Devices.Radios): Bluetooth über BlueZ ----
    public enum RadioKind { Other, WiFi, MobileBroadband, Bluetooth, FM }
    public enum RadioState { Unknown, On, Off, Disabled }
    public enum RadioAccessStatus { Unspecified, Allowed, DeniedByUser, DeniedBySystem }

    public sealed class Radio
    {
        public RadioKind Kind { get; private set; }
        public RadioState State { get; private set; }
        public string Name { get; private set; }

        public static async Task<IReadOnlyList<Radio>> GetRadiosAsync()
        {
            var list = new List<Radio>();
            var on = await BtScanner.PoweredAsync();
            if (on.HasValue) list.Add(new Radio { Kind = RadioKind.Bluetooth, Name = "Bluetooth", State = on.Value ? RadioState.On : RadioState.Off });
            return list;
        }

        public static Task<RadioAccessStatus> RequestAccessAsync() => Task.FromResult(RadioAccessStatus.Allowed);

        public async Task<RadioAccessStatus> SetStateAsync(RadioState s)
        {
            if (Kind != RadioKind.Bluetooth) return RadioAccessStatus.DeniedBySystem;
            await BtScanner.SetPoweredAsync(s == RadioState.On);
            State = s;
            return RadioAccessStatus.Allowed;
        }
    }
}
