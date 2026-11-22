param([string]$Label = 'state', [string]$OutDir = '\\host.lan\Data')
# Collects everything the ZoomIN setup/uninstall touches; output goes to \\host.lan\Data\<Label>.txt
$out = Join-Path $OutDir "$Label.txt"
try { Start-Transcript -LiteralPath (Join-Path $OutDir "transcript-$Label.txt") -Force | Out-Null } catch { Write-Host "Transcript: $_" }
trap { Write-Host "FEHLER: $_" -ForegroundColor Red; Read-Host 'Enter zum Beenden'; break }
$r = [System.Collections.Generic.List[string]]::new()
function Add-Line($s) { $r.Add([string]$s) }

Add-Type -TypeDefinition @"
using System; using System.Runtime.InteropServices;
public static class Tok {
  [DllImport("advapi32.dll", SetLastError=true)] static extern bool OpenProcessToken(IntPtr p, uint a, out IntPtr t);
  [DllImport("advapi32.dll", SetLastError=true)] static extern bool GetTokenInformation(IntPtr t, int c, out int v, int l, out int rl);
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, int id);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowDisplayAffinity(IntPtr h, out uint a);
  public static int UiAccess(int pid) {
    IntPtr p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return -1;
    IntPtr t; if (!OpenProcessToken(p, 8, out t)) { CloseHandle(p); return -2; }
    int v, l; bool ok = GetTokenInformation(t, 26, out v, 4, out l);
    CloseHandle(t); CloseHandle(p); return ok ? v : -3;
  }
}
"@

Add-Line "=== $Label $(Get-Date -Format s)"
$os = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
Add-Line "OS: $($os.ProductName) $($os.DisplayVersion) Build $($os.CurrentBuild).$($os.UBR) $($os.EditionID)"
$uac = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
Add-Line "UAC: EnableLUA=$($uac.EnableLUA) ConsentPromptBehaviorAdmin=$($uac.ConsentPromptBehaviorAdmin) PromptOnSecureDesktop=$($uac.PromptOnSecureDesktop) EnableSecureUIAPaths=$($uac.EnableSecureUIAPaths) EnableUIADesktopToggle=$($uac.EnableUIADesktopToggle)"
Add-Line "Benutzer: $env:USERNAME Admin=$(([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrators'))"

Add-Line '--- Program Files\ZoomIN'
$pf = 'C:\Program Files\ZoomIN'
if (Test-Path $pf) {
  Get-ChildItem $pf -Force | ForEach-Object { Add-Line ("{0} {1} {2}" -f $_.Name, $_.Attributes, $_.Target) }
  Get-ChildItem $pf -Recurse -Filter ZoomIN.exe -ErrorAction SilentlyContinue | ForEach-Object {
    $sig = Get-AuthenticodeSignature $_.FullName
    Add-Line ("{0} | {1} | {2} | {3}" -f $_.FullName, $_.VersionInfo.ProductVersion, $sig.Status, $sig.SignerCertificate.Subject)
  }
} else { Add-Line 'fehlt' }

Add-Line '--- Zertifikate CN=ZoomIN*'
foreach ($s in 'Root', 'TrustedPublisher', 'My', 'AuthRoot') {
  foreach ($loc in 'LocalMachine', 'CurrentUser') {
    Get-ChildItem "Cert:\$loc\$s" -ErrorAction SilentlyContinue | Where-Object Subject -like '*ZoomIN*' | ForEach-Object {
      Add-Line ("{0}\{1} | {2} | {3} | PrivateKey={4} | bis {5}" -f $loc, $s, $_.Subject, $_.Thumbprint, $_.HasPrivateKey, $_.NotAfter.ToString('yyyy-MM-dd'))
    }
  }
}
Add-Line '--- CNG-Maschinenschluessel (Anzahl Dateien, neueste)'
$mk = "$env:ProgramData\Microsoft\Crypto\Keys"
if (Test-Path $mk) { $k = Get-ChildItem $mk -Force -ErrorAction SilentlyContinue; Add-Line ("{0} Dateien, neueste {1}" -f $k.Count, ($k | Sort-Object LastWriteTime | Select-Object -Last 1).LastWriteTime) }

Add-Line '--- Apps-Eintraege'
'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*' |
  ForEach-Object { Get-ItemProperty $_ -ErrorAction SilentlyContinue } | Where-Object DisplayName -like '*ZoomIN*' |
  ForEach-Object { Add-Line ("{0} | {1} | {2} | {3}" -f $_.PSPath.Split(':')[-1], $_.DisplayName, $_.DisplayVersion, $_.UninstallString) }

Add-Line '--- Registry HKLM\SOFTWARE\ZoomIN und ATs\ZoomIN, Accessibility-Liste'
foreach ($k in 'HKLM:\SOFTWARE\ZoomIN', 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\ZoomIN') {
  if (Test-Path $k) { Add-Line "$k vorhanden"; (Get-ItemProperty $k).PSObject.Properties | Where-Object Name -notlike 'PS*' | ForEach-Object { Add-Line "  $($_.Name)=$($_.Value)" } } else { Add-Line "$k fehlt" }
}
foreach ($k in 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility', 'HKCU:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility') {
  $c = (Get-ItemProperty $k -ErrorAction SilentlyContinue).Configuration; Add-Line "$k Configuration=$c"
}
$run = Get-ItemProperty 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue
Add-Line ("HKCU Run ZoomIN=" + $run.ZoomIN)

Add-Line '--- Geplante Aufgaben'
Get-ChildItem "$env:windir\System32\Tasks" -Force -ErrorAction SilentlyContinue | Where-Object Name -like '*ZoomIN*' | ForEach-Object { Add-Line $_.Name }

Add-Line '--- Verknuepfungen'
foreach ($p in "$env:ProgramData\Microsoft\Windows\Start Menu\Programs", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs", "$env:PUBLIC\Desktop", [Environment]::GetFolderPath('Desktop')) {
  Get-ChildItem $p -Recurse -Filter 'ZoomIN*.lnk' -ErrorAction SilentlyContinue | ForEach-Object { Add-Line $_.FullName }
}

Add-Line '--- Benutzerordner'
foreach ($p in "$env:APPDATA\ZoomIN", "$env:LOCALAPPDATA\ZoomIN") {
  if (Test-Path $p) { Add-Line "$p vorhanden:"; Get-ChildItem $p -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { Add-Line ("  {0} {1}" -f $_.FullName.Substring($p.Length), $_.Length) } } else { Add-Line "$p fehlt" }
}

Add-Line '--- Prozesse'
Get-Process ZoomIN* -ErrorAction SilentlyContinue | ForEach-Object {
  Add-Line ("{0} pid {1} | {2} | UIAccess={3} | Session {4}" -f $_.Name, $_.Id, $_.Path, [Tok]::UiAccess($_.Id), $_.SessionId)
}
$h = [Tok]::FindWindow('ZoomIN.Overlay', $null)
if ($h -ne [IntPtr]::Zero) { $a = 0; [void][Tok]::GetWindowDisplayAffinity($h, [ref]$a); Add-Line ("Overlay-Fenster: sichtbar={0} Affinity=0x{1:X}" -f [Tok]::IsWindowVisible($h), $a) } else { Add-Line 'Overlay-Fenster: keins' }

# Copy own logs for later analysis (no user content per ADR-0019)
$logs = "$env:LOCALAPPDATA\ZoomIN"
if (Test-Path $logs) { $dst = Join-Path $OutDir "logs-$Label"; New-Item -ItemType Directory -Force $dst | Out-Null; Copy-Item "$logs\*" $dst -Recurse -Force -ErrorAction SilentlyContinue }
$setupLogs = Get-ChildItem $env:TEMP -Recurse -Filter '*ZoomIN*' -ErrorAction SilentlyContinue | Select-Object -First 20
foreach ($f in $setupLogs) { Add-Line ("TEMP: {0}" -f $f.FullName) }

$r | Set-Content -LiteralPath $out -Encoding UTF8
"geschrieben: $out"
Stop-Transcript | Out-Null
Start-Sleep 3
