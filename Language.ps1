. "$PSScriptRoot\Strings.ps1"
Add-Type -AssemblyName System.Windows.Forms
[Windows.Forms.Application]::EnableVisualStyles()
$form = New-Object Windows.Forms.Form
$form.Text = 'SteamFSE · Language'
$form.AutoScaleMode = 'Dpi'
$form.Width = 390
$form.Height = 490
$list = New-Object Windows.Forms.ListBox
$list.Dock = 'Fill'
$list.Font = New-Object Drawing.Font('Segoe UI', 16)
$list.Items.AddRange(@('Auto · Windows','한국어','English','日本語','简体中文','Español','Português (BR)','Deutsch','Français'))
$list.SelectedIndex = $appChoice + 1
$ok = New-Object Windows.Forms.Button
$ok.Text = 'OK'
$ok.Height = 58
$ok.Dock = 'Bottom'
$ok.DialogResult = 'OK'
$form.Controls.Add($list)
$form.Controls.Add($ok)
if ($form.ShowDialog() -eq 'OK') {
    $pref = 'auto'
    if ($list.SelectedIndex -gt 0) { $pref = $appCodes[$list.SelectedIndex-1] }
    [IO.File]::WriteAllText($appPref,$pref)
}
$form.Dispose()
