# Wandelt eine WPF-Quelldatei der Windows-Version mechanisch in Avalonia-Code um.
# Danach bleiben Stellen, die von Hand angepasst werden (Animationen, Maus-Erfassung, Geometrien).
param([string]$In, [string]$Out)

$s = [IO.File]::ReadAllText($In)

# --- using-Block ersetzen ---
$s = [regex]::Replace($s, '(?m)^using System\.Windows[\w\.]*;\r?\n', '')
$s = [regex]::Replace($s, '(?m)^using Microsoft\.Win32[\w\.]*;\r?\n', '')
$s = [regex]::Replace($s, '(?m)^using Windows\.[\w\.]+;\r?\n', '')
$avalonia = @"
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

"@
$s = [regex]::Replace($s, '(?m)^(namespace DynamicIsland)', ($avalonia -replace '\$','$$$$') + '$1', 1)

# --- voll qualifizierte WPF-Namen ---
$s = [regex]::Replace($s, '\bSystem\.Windows\.(Media\.Animation|Media\.Imaging|Media\.Effects|Media|Controls\.Primitives|Controls|Input|Shapes|Threading|Data|Documents)\.', '')
$s = [regex]::Replace($s, '\bSystem\.Windows\.(?!Forms)', '')

# --- Typen ---
$s = [regex]::Replace($s, '\bFrameworkElement\b', 'Control')
$s = [regex]::Replace($s, '\bUIElement\b', 'Control')
$s = [regex]::Replace($s, '(?<![\w\.])Brush\b(?!es)', 'IBrush')
$s = [regex]::Replace($s, '\bFontWeights\.', 'FontWeight.')
$s = [regex]::Replace($s, '\bCursors\.Hand\b', 'new Cursor(StandardCursorType.Hand)')
$s = [regex]::Replace($s, '\bCursors\.Arrow\b', 'new Cursor(StandardCursorType.Arrow)')
$s = [regex]::Replace($s, '\bCursors\.IBeam\b', 'new Cursor(StandardCursorType.Ibeam)')
$s = [regex]::Replace($s, '\.ActualWidth\b', '.Bounds.Width')
$s = [regex]::Replace($s, '\.ActualHeight\b', '.Bounds.Height')
$s = [regex]::Replace($s, '(?<![\w\.])ActualWidth\b', 'Bounds.Width')
$s = [regex]::Replace($s, '(?<![\w\.])ActualHeight\b', 'Bounds.Height')
$s = [regex]::Replace($s, '\bIsMouseOver\b', 'IsPointerOver')
$s = [regex]::Replace($s, '\bBitmapSource\b', 'Bitmap')
$s = [regex]::Replace($s, '\bImageSource\b', 'IImage')
$s = [regex]::Replace($s, '\bStrokeStartLineCap\s*=\s*PenLineCap\.Round,\s*StrokeEndLineCap\s*=\s*PenLineCap\.Round', 'StrokeLineCap = PenLineCap.Round')
$s = [regex]::Replace($s, '\bStrokeStartLineCap\b', 'StrokeLineCap')
$s = [regex]::Replace($s, ',?\s*StrokeEndLineCap\s*=\s*PenLineCap\.\w+', '')
$s = [regex]::Replace($s, '\bStrokeLineJoin\b', 'StrokeJoin')

# --- Sichtbarkeit ---
$s = [regex]::Replace($s, '\.Visibility\s*=\s*([^;\r\n]+?)\s*\?\s*Visibility\.Visible\s*:\s*Visibility\.(Collapsed|Hidden)\s*;', '.IsVisible = $1;')
$s = [regex]::Replace($s, '\.Visibility\s*=\s*([^;\r\n]+?)\s*\?\s*Visibility\.(Collapsed|Hidden)\s*:\s*Visibility\.Visible\s*;', '.IsVisible = !($1);')
$s = [regex]::Replace($s, '(?<![\w\.])Visibility\s*=\s*([^;\r\n,}]+?)\s*\?\s*Visibility\.Visible\s*:\s*Visibility\.(Collapsed|Hidden)', 'IsVisible = $1')
$s = [regex]::Replace($s, '(?<![\w\.])Visibility\s*=\s*([^;\r\n,}]+?)\s*\?\s*Visibility\.(Collapsed|Hidden)\s*:\s*Visibility\.Visible', 'IsVisible = !($1)')
$s = [regex]::Replace($s, '\bVisibility\s*=\s*Visibility\.(Collapsed|Hidden)', 'IsVisible = false')
$s = [regex]::Replace($s, '\bVisibility\s*=\s*Visibility\.Visible', 'IsVisible = true')
$s = [regex]::Replace($s, '\.Visibility\s*==\s*Visibility\.Visible', '.IsVisible')
$s = [regex]::Replace($s, '\.Visibility\s*!=\s*Visibility\.Visible', '.IsVisible == false')
$s = [regex]::Replace($s, '\.Visibility\s*==\s*Visibility\.Collapsed', '.IsVisible == false')

# --- Ereignisse ---
$s = [regex]::Replace($s, '\bMouseEnter\b', 'PointerEntered')
$s = [regex]::Replace($s, '\bMouseLeave\b', 'PointerExited')
$s = [regex]::Replace($s, '\bMouseLeftButtonDown\b', 'PointerPressed')
$s = [regex]::Replace($s, '\bMouseLeftButtonUp\b', 'PointerReleased')
$s = [regex]::Replace($s, '(?<!Preview)\bMouseMove\b', 'PointerMoved')
$s = [regex]::Replace($s, '(?<!Preview)\bMouseWheel\b', 'PointerWheelChanged')
$s = [regex]::Replace($s, '\bMouseButtonEventArgs\b', 'PointerReleasedEventArgs')
$s = [regex]::Replace($s, '\bMouseEventArgs\b', 'PointerEventArgs')
$s = [regex]::Replace($s, '\bRoutedEventArgs\b', 'Avalonia.Interactivity.RoutedEventArgs')

# --- Sonstiges ---
$s = [regex]::Replace($s, '\s*\w+\.Freeze\(\);', '')
$s = [regex]::Replace($s, 'Panel\.SetZIndex\((\w+),\s*([^)]+)\);', '$1.ZIndex = $2;')
$s = [regex]::Replace($s, '\bDispatcher\.BeginInvoke\(new Action\(([^()]+)\)\s*,\s*DispatcherPriority\.(\w+)\)', 'Dispatcher.UIThread.Post($1, DispatcherPriority.$2)')
$s = [regex]::Replace($s, '\bDispatcher\.BeginInvoke\(new Action\(([^()]+)\)\)', 'Dispatcher.UIThread.Post($1)')
$s = [regex]::Replace($s, '\bDispatcherPriority\.ApplicationIdle\b', 'DispatcherPriority.Background')
$s = [regex]::Replace($s, '\bDispatcherPriority\.ContextIdle\b', 'DispatcherPriority.Background')
$s = [regex]::Replace($s, '\bFontNumeralAlignment\b', 'FontFeature')
$s = [regex]::Replace($s, 'RenderTransformOrigin\s*=\s*new Point\(([\d\.]+),\s*([\d\.]+)\)', 'RenderTransformOrigin = new RelativePoint($1, $2, RelativeUnit.Relative)')
$s = [regex]::Replace($s, '\.RenderTransformOrigin\s*=\s*new Point\(([\d\.]+),\s*([\d\.]+)\)', '.RenderTransformOrigin = new RelativePoint($1, $2, RelativeUnit.Relative)')
$s = [regex]::Replace($s, '\bnew GridLength\(1,\s*GridUnitType\.Star\)', 'new GridLength(1, GridUnitType.Star)')
$s = [regex]::Replace($s, '\.ToolTip\s*=\s*([^;]+);', '.SetValue(ToolTip.TipProperty, $1);')
$s = [regex]::Replace($s, '([,{]\s*)ToolTip\s*=\s*', '$1[ToolTip.TipProperty] = ')
$s = [regex]::Replace($s, '\bDropShadowEffect\b', 'DropShadowDirectionEffect')
$s = [regex]::Replace($s, '\bTextBlock\s+(\w+)\s*=\s*Ui\.Glyph\(', 'GlyphView $1 = Ui.Glyph(')
$s = [regex]::Replace($s, '\bvar\s+(\w+)\s*=\s*\(TextBlock\)', 'var $1 = ')

[IO.File]::WriteAllText($Out, $s, (New-Object Text.UTF8Encoding($false)))
