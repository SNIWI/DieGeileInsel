# Zweiter Durchgang nach wpf2ava.ps1 (darf mehrfach laufen): Ereignisse, Pfade, Kleinigkeiten.
param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Files)

# Handler bis zum Ende der Anweisung: Klammern ausgeglichen, ';' nur innerhalb von { }
$H = '(?<h>(?>[^;{}()"]+|"(?:[^"\\]|\\.)*"|\((?<p>)|\)(?<-p>)|\{(?<b>)|\}(?<-b>)|(?(b);|(?!)))*(?(p)(?!))(?(b)(?!)))'
$T = '(?<![\w\.])(?:(?<t>(?:this|[A-Za-z_]\w*)(?:\.[A-Za-z_]\w*)*)\.)?'

$events = [ordered]@{
    'PreviewMouseLeftButtonDown' = 'PreviewLeftDown'
    'PreviewMouseLeftButtonUp'   = 'PreviewLeftUp'
    'PreviewMouseDown'           = 'PreviewAnyDown'
    'PreviewMouseMove'           = 'PreviewMove'
    'PreviewMouseWheel'          = 'PreviewWheel'
    'PreviewKeyDown'             = 'PreviewKeyDown'
    'PreviewKeyUp'               = 'PreviewKeyUp'
    'MouseRightButtonDown'       = 'RightDown'
    'MouseRightButtonUp'         = 'RightUp'
    'MouseDown'                  = 'AnyDown'
    'MouseUp'                    = 'AnyUp'
    'LostKeyboardFocus'          = 'LostKeyboardFocus'
    'GotKeyboardFocus'           = 'GotKeyboardFocus'
    'LostMouseCapture'           = 'LostMouseCapture'
    'DragEnter'                  = 'DragEnter'
    'DragOver'                   = 'DragOver'
    'DragLeave'                  = 'DragLeave'
    'Drop'                       = 'Drop'
    'PointerPressed'             = 'LeftDown'
    'PointerReleased'            = 'LeftUp'
}

foreach ($f in $Files) {
    $s = [IO.File]::ReadAllText($f)
    $o = $s

    foreach ($k in $events.Keys) {
        $m = $events[$k]
        $s = [regex]::Replace($s, $T + $k + '\s*\+=\s*' + $H + ';', {
            param($x)
            $t = if ($x.Groups['t'].Success) { $x.Groups['t'].Value } else { 'this' }
            "WpfEvents.$m($t, $($x.Groups['h'].Value.Trim()));"
        })
    }

    # System.IO.Path neben Avalonia-Path
    $s = [regex]::Replace($s, '(?<![\w\.])Path\.(Combine|GetFileName|GetFileNameWithoutExtension|GetDirectoryName|GetExtension|GetTempPath|GetTempFileName|GetFullPath|GetInvalidFileNameChars|GetInvalidPathChars|ChangeExtension|DirectorySeparatorChar|IsPathRooted|GetRandomFileName|HasExtension|GetPathRoot|Join)\b', 'System.IO.Path.$1')
    if ($s -match '(?m)^using Avalonia\.Controls\.Shapes;' -and $s -notmatch '(?m)^using Path = ') {
        $s = [regex]::Replace($s, '(?m)^using Avalonia\.Controls\.Shapes;', "using Avalonia.Controls.Shapes;`r`nusing Path = Avalonia.Controls.Shapes.Path;", 1)
    }
    if ($s -notmatch '(?m)^using Avalonia\.Controls\.Documents;') {
        $s = [regex]::Replace($s, '(?m)^using Avalonia\.Controls;', "using Avalonia.Controls;`r`nusing Avalonia.Controls.Documents;", 1)
    }

    $s = [regex]::Replace($s, 'RenderOptions\.SetBitmapScalingMode\(([^,]+),\s*BitmapScalingMode\.\w+\)', 'RenderOptions.SetBitmapInterpolationMode($1, BitmapInterpolationMode.HighQuality)')
    $s = [regex]::Replace($s, ',\s*RenderingBias\s*=\s*RenderingBias\.\w+', '')
    $s = [regex]::Replace($s, 'RenderingBias\s*=\s*RenderingBias\.\w+\s*,\s*', '')
    $s = [regex]::Replace($s, '(?m)^(\s*)FocusVisualStyle\s*=\s*null\s*,\s*\r?\n', '')
    $s = [regex]::Replace($s, '(?m)^(\s*)(Vertical|Horizontal)ScrollBarVisibility\s*=\s*ScrollBarVisibility', '$1[ScrollViewer.$2ScrollBarVisibilityProperty] = ScrollBarVisibility')
    $s = [regex]::Replace($s, '\bFontFeature\.Tabular\b', 'NumeralAlignment.Tabular')
    $s = [regex]::Replace($s, '(?<![\w\.])e\.Delta(?![\w\.])', 'Wpf.WheelDelta(e)')
    $s = [regex]::Replace($s, '(?<![\w\.])(CaptureMouse|ReleaseMouseCapture)\(\)', 'this.$1()')
    $s = [regex]::Replace($s, '\bFillRule\.Nonzero\b', 'FillRule.NonZero')
    $s = [regex]::Replace($s, '\bTransform\.Identity\b', 'null')
    $s = [regex]::Replace($s, '(?<![\w\.])Dispatcher\.BeginInvoke\(', 'Dispatcher.UIThread.BeginInvoke(')
    $s = [regex]::Replace($s, '(?<![\w\.])Clipboard\.(SetText|GetText|ContainsText|ContainsImage|GetImage|SetImage|ContainsFileDropList|GetFileDropList|SetFileDropList)\(', 'DynamicIsland.Clipboard.$1(')
    $s = [regex]::Replace($s, '(?<![\w\.])(SourceInitialized|ContentRendered)\s*\+=', 'Opened +=')
    $s = [regex]::Replace($s, '\bMicrosoft\.Win32\.(OpenFileDialog|OpenFolderDialog|SaveFileDialog)\b', '$1')
    $s = [regex]::Replace($s, '\b(cm|menu|ctx|m)\.IsOpen\s*=\s*true;', '$1.Open($1.PlacementTarget);')
    $s = [regex]::Replace($s, '\{\s*Owner\s*=\s*this\s*\}\.Show\(\)', '.Show(this)')
    $s = [regex]::Replace($s, '\bDataFormats\.UnicodeText\b', 'DataFormats.Text')
    $s = [regex]::Replace($s, '\bDataFormats\.FileDrop\b', 'DataFormats.Files')
    $s = [regex]::Replace($s, '\bnew LinearGradientBrush\(', 'Gradient.Linear(')
    $s = [regex]::Replace($s, '\bPointCollection\b', 'Points')
    $s = [regex]::Replace($s, '(?m)^\s*\w+\.LineStackingStrategy\s*=\s*LineStackingStrategy\.\w+;\r?\n', '')

    if ($s -ne $o) { [IO.File]::WriteAllText($f, $s, (New-Object Text.UTF8Encoding($false))); Write-Output "geändert: $f" }
}
