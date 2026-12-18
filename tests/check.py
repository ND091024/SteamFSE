"""Build a simulation from the actual shell loop. Never include it in the installer."""
from pathlib import Path
import zipfile
s = Path('Launcher.cs').read_text(encoding='utf-8-sig')
assert 'TEST02' not in s and 'PRIVATE' not in s
for path in ('Launcher.cs', 'AppxManifest.xml'):
    assert Path(path).read_bytes() == (Path('Source') / path).read_bytes()
assert s.count('SteamController.LaunchSteamGamepad(') == 2
assert s.count('SteamController.RequestGamepadUi(') == 2
assert s.count('SteamController.RequestMode(') == 2
assert 'if (SteamController.SteamPid() == steamPid)' in s
assert 'if (black && !reopened && TryReopen(window, false))' in s
assert 'SteamController.LaunchSteamGamepad(coverAlive)' in s
assert 'SteamController.RequestGamepadUi();' in s[:s.index('private static Process StartBootSplash')]
def change(old,new):
    global s
    assert s.count(old)==1,old
    s=s.replace(old,new)
def stub(signature,body):
    start = s.index('{',s.index(signature))
    end = s.index('\n        }',start)
    change(s[start:end],'{ '+body)
change('private static void HeadlessShellLoop','internal static void HeadlessShellLoop')
change('bool activated = activateEvent.WaitOne(lastPid == 0 ? 5000 : exitFocus.Interval);',
       'if (FocusTests.step == 50) return; bool activated = FocusTests.Next();')
change('Log("Headless loop exception: " + ex.Message);','throw new Exception("Simulation failed", ex);')
change('int pid = watch.Poll();','int pid = FocusTests.pid;')
change('if (recoveryTick != 0) Thread.Sleep(750);','')
stub('internal static int SteamPid()', 'return FocusTests.pid;')
stub('public static void LaunchSteamGamepad(bool', 'FocusTests.launches++;')
stub('internal static bool RequestMode(', 'FocusTests.opens++; return true;')
stub('private uint? SampleGame()', 'FocusTests.ticks++; return FocusTests.game;')
stub('private static uint OtherRunningApp()', 'return 0;')
stub('private IntPtr ResolveTarget()', 'return IntPtr.Zero;')
stub('internal static void Log(string text)', '')
assert s.count('{') == s.count('}')
Path('out').mkdir(exist_ok=True)
Path('out/Simulated.cs').write_text(s,encoding='utf-8-sig')
with zipfile.ZipFile('out/payload.zip') as payload:
    assert payload.testzip() is None
    assert payload.read('Launcher.cs')==Path('Launcher.cs').read_bytes()
    assert len([n for n in payload.namelist() if n.startswith('Assets/')])==7
    assert payload.read('Assets/SteamFSE.ico')==Path('Assets/SteamFSE.ico').read_bytes()
    assert b'ms-settings:gaming-fullscreen' in payload.read('Tools/Home.ps1')
    assert b'TEST04' not in payload.read('Install-SteamFSE.ps1')
    assert b'--check-launcher' in payload.read('Install-SteamFSE.ps1')
    for name in payload.namelist():
        assert not name.startswith(('Frames/', 'tests/', 'Source/', 'out/'))
        assert Path(name).suffix.lower() in {'', '.ps1','.cmd','.cs','.png','.ico','.xml','.sccd','.md','.txt'}
        if name.endswith('.png'): assert name.startswith('Assets/') and 'splash' not in name.lower()
print('Public installer payload and launch paths checked.')
