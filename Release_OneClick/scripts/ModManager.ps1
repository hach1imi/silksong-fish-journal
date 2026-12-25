param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("Install", "Uninstall", "BackupSave")]
    [string]$Action,

    [string]$GameDir = "",
    [switch]$SkipSaveBackup,
    [switch]$RemoveBepInEx,
    [switch]$NonInteractive
)

$ErrorActionPreference = "Stop"

try {
    [Console]::OutputEncoding = [System.Text.Encoding]::UTF8
} catch {}

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$PackageRoot = Split-Path -Parent $ScriptDir
$PayloadBepInEx = Join-Path $PackageRoot "payload\bepinex"
$PayloadPluginDll = Join-Path $PackageRoot "payload\plugin\SilksongFishingJournal.dll"

$ModVersion = "1.0.1"
$ModPluginSubdir = "SilksongFishingJournal"
$ModDllName = "SilksongFishingJournal.dll"
$ModConfigName = "com.antigravity.silksong.fishingjournal.cfg"
$GameExeName = "Hollow Knight Silksong.exe"

function Write-Header([string]$Title) {
    Write-Host ""
    Write-Host "============================================================" -ForegroundColor Cyan
    Write-Host "  $Title" -ForegroundColor Cyan
    Write-Host "============================================================" -ForegroundColor Cyan
    Write-Host ""
}

function Write-Step([string]$Msg) {
    Write-Host "[*] $Msg" -ForegroundColor White
}

function Write-Ok([string]$Msg) {
    Write-Host "[OK] $Msg" -ForegroundColor Green
}

function Write-Warn([string]$Msg) {
    Write-Host "[!] $Msg" -ForegroundColor Yellow
}

function Write-Err([string]$Msg) {
    Write-Host "[X] $Msg" -ForegroundColor Red
}

function Test-ValidGameDir([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return $false }
    if (-not (Test-Path -LiteralPath $Path -PathType Container)) { return $false }
    return (Test-Path -LiteralPath (Join-Path $Path $GameExeName) -PathType Leaf)
}

function Find-SilksongDir {
    if (Test-ValidGameDir $GameDir) {
        return $GameDir
    }

    $candidates = New-Object System.Collections.Generic.List[string]

    # 1. Read Steam install path & libraryfolders.vdf from Registry
    try {
        $steamReg = Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue
        if ($steamReg -and $steamReg.SteamPath) {
            $steamRoot = $steamReg.SteamPath -replace '/', '\'
            $candidates.Add((Join-Path $steamRoot "steamapps\common\Hollow Knight Silksong"))

            $vdfPath = Join-Path $steamRoot "steamapps\libraryfolders.vdf"
            if (Test-Path -LiteralPath $vdfPath) {
                $vdfLines = Get-Content -LiteralPath $vdfPath -ErrorAction SilentlyContinue
                foreach ($line in $vdfLines) {
                    if ($line -match '"path"\s+"([^"]+)"') {
                        $libPath = $Matches[1] -replace '\\\\', '\'
                        $candidates.Add((Join-Path $libPath "steamapps\common\Hollow Knight Silksong"))
                    }
                }
            }
        }
    } catch {}

    # 2. Check common paths across fixed drives
    foreach ($drive in @("C:", "D:", "E:", "F:", "G:")) {
        $candidates.Add("$drive\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong")
        $candidates.Add("$drive\Program Files\Steam\steamapps\common\Hollow Knight Silksong")
        $candidates.Add("$drive\SteamLibrary\steamapps\common\Hollow Knight Silksong")
        $candidates.Add("$drive\Steam\steamapps\common\Hollow Knight Silksong")
        $candidates.Add("$drive\Games\Steam\steamapps\common\Hollow Knight Silksong")
    }

    foreach ($cand in $candidates) {
        if (Test-ValidGameDir $cand) {
            return $cand
        }
    }

    if ($NonInteractive) {
        return $null
    }

    # 3. Fallback: native Windows folder picker
    Write-Warn "未自动检测到丝之歌游戏目录，请在弹出窗口中选择包含「$GameExeName」的文件夹..."
    try {
        Add-Type -AssemblyName System.Windows.Forms
        $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
        $dialog.Description = "请选择 Hollow Knight Silksong 游戏安装目录（包含 Hollow Knight Silksong.exe）"
        $dialog.ShowNewFolderButton = $false
        if ($dialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) {
            if (Test-ValidGameDir $dialog.SelectedPath) {
                return $dialog.SelectedPath
            } else {
                Write-Err "所选目录中未找到「$GameExeName」：$($dialog.SelectedPath)"
                return $null
            }
        }
    } catch {
        Write-Err "无法打开文件夹选择框，请手动通过参数 -GameDir 指定路径。"
    }

    return $null
}

function Test-GameRunning {
    $proc = Get-Process -Name "Hollow Knight Silksong" -ErrorAction SilentlyContinue
    return ($null -ne $proc)
}

function Backup-SilksongSaves {
    $saveRoot = Join-Path $env:USERPROFILE "AppData\LocalLow\Team Cherry\Hollow Knight Silksong"
    if (-not (Test-Path -LiteralPath $saveRoot -PathType Container)) {
        Write-Warn "未找到默认存档目录（可能尚未运行过游戏）：$saveRoot"
        return $false
    }

    $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $backupDir = Join-Path $env:USERPROFILE "AppData\LocalLow\Team Cherry\Hollow Knight Silksong_Backup_$timestamp"
    New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
    Copy-Item -Path "$saveRoot\*" -Destination $backupDir -Recurse -Force
    $count = (Get-ChildItem -LiteralPath $backupDir -Recurse -File).Count
    Write-Ok "存档已完整备份（共 $count 个文件）："
    Write-Host "     $backupDir" -ForegroundColor Gray
    return $true
}

function Invoke-Install {
    Write-Header "《空洞骑士：丝之歌》钓鱼笔记 Mod v$ModVersion - 一键安装"

    if (-not (Test-Path -LiteralPath $PayloadPluginDll -PathType Leaf)) {
        Write-Err "安装包不完整，缺少插件文件：$PayloadPluginDll"
        exit 1
    }
    if (-not (Test-Path -LiteralPath $PayloadBepInEx -PathType Container)) {
        Write-Err "安装包不完整，缺少 BepInEx 文件：$PayloadBepInEx"
        exit 1
    }

    $targetDir = Find-SilksongDir
    if (-not $targetDir) {
        Write-Err "未找到有效的丝之歌游戏目录，安装已取消。"
        exit 1
    }
    Write-Ok "已定位游戏目录：$targetDir"

    $isRunning = Test-GameRunning
    if ($isRunning) {
        Write-Warn "检测到「Hollow Knight Silksong」正在运行！"
        Write-Warn "如果出现文件占用提示，请先关闭游戏后重新运行一键安装；若安装成功请重启游戏生效。"
    }

    if (-not $SkipSaveBackup) {
        Write-Step "正在备份存档..."
        Backup-SilksongSaves | Out-Null
    }

    # Check whether BepInEx is already installed
    $bepCoreDll = Join-Path $targetDir "BepInEx\core\BepInEx.dll"
    $winhttpDll = Join-Path $targetDir "winhttp.dll"
    $bepAlreadyInstalled = (Test-Path -LiteralPath $bepCoreDll) -and (Test-Path -LiteralPath $winhttpDll)

    if (-not $bepAlreadyInstalled) {
        Write-Step "正在安装 BepInExPack_Silksong 框架（不修改任何原版文件）..."
        Copy-Item -Path "$PayloadBepInEx\*" -Destination $targetDir -Recurse -Force
        Write-Ok "BepInEx 框架安装完成。"
    } else {
        Write-Ok "检测到已安装 BepInEx，保留现有配置及其他 Mod 不变。"
    }

    Write-Step "正在安装钓鱼笔记 Mod (v$ModVersion)..."
    $pluginDir = Join-Path $targetDir "BepInEx\plugins\$ModPluginSubdir"
    New-Item -ItemType Directory -Force -Path $pluginDir | Out-Null
    $destDll = Join-Path $pluginDir $ModDllName

    try {
        Copy-Item -LiteralPath $PayloadPluginDll -Destination $destDll -Force
    } catch {
        Write-Err "复制 Mod 文件失败（可能游戏正在运行并锁定了 DLL，或需要以管理员身份运行）："
        Write-Host "     $($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }

    Write-Ok "钓鱼笔记 Mod 安装完成！"
    Write-Host ""
    Write-Host "  插件路径：$destDll" -ForegroundColor Gray
    Write-Host "  使用方法：启动游戏进入存档 -> 打开物品栏 -> 向右翻页到地图后即可看到「钓鱼笔记」。" -ForegroundColor Green
    Write-Host "  快捷筛选：在钓鱼笔记页按额外键（Extra）可切换 全部 / 未捕获 / 背包待提交 / 当前区域。" -ForegroundColor Green
    if ($isRunning) {
        Write-Warn "请重启游戏以加载最新 Mod！"
    }
}

function Invoke-Uninstall {
    Write-Header "《空洞骑士：丝之歌》钓鱼笔记 Mod - 一键卸载"

    $targetDir = Find-SilksongDir
    if (-not $targetDir) {
        Write-Err "未找到有效的丝之歌游戏目录，卸载已取消。"
        exit 1
    }
    Write-Ok "已定位游戏目录：$targetDir"

    if (Test-GameRunning) {
        Write-Warn "检测到「Hollow Knight Silksong」正在运行！建议先关闭游戏再执行卸载，否则框架文件可能被占用。"
        if (-not $NonInteractive) {
            $cont = Read-Host "仍要继续卸载吗？(Y/N，建议输入 N 先关闭游戏)"
            if ($cont -notmatch '^[Yy]$') {
                Write-Host "已取消卸载。" -ForegroundColor Yellow
                exit 0
            }
        }
    }

    $removedAny = $false
    $pluginSubdir = Join-Path $targetDir "BepInEx\plugins\$ModPluginSubdir"
    $looseDll = Join-Path $targetDir "BepInEx\plugins\$ModDllName"
    $configPath = Join-Path $targetDir "BepInEx\config\$ModConfigName"

    if (Test-Path -LiteralPath $pluginSubdir) {
        Write-Step "正在移除钓鱼笔记插件目录..."
        Remove-Item -LiteralPath $pluginSubdir -Recurse -Force
        Write-Ok "已移除：$pluginSubdir"
        $removedAny = $true
    }

    if (Test-Path -LiteralPath $looseDll) {
        Remove-Item -LiteralPath $looseDll -Force
        Write-Ok "已移除：$looseDll"
        $removedAny = $true
    }

    if (Test-Path -LiteralPath $configPath) {
        Remove-Item -LiteralPath $configPath -Force
        Write-Ok "已移除插件配置：$configPath"
        $removedAny = $true
    }

    if (-not $removedAny) {
        Write-Warn "未检测到钓鱼笔记插件文件（可能已卸载）。"
    }

    # Check if BepInEx exists and whether any other mods remain
    $bepDir = Join-Path $targetDir "BepInEx"
    $winhttpPath = Join-Path $targetDir "winhttp.dll"
    $hasBepInEx = (Test-Path -LiteralPath $bepDir) -or (Test-Path -LiteralPath $winhttpPath)

    if ($hasBepInEx) {
        $otherFiles = @()
        $pluginsRoot = Join-Path $bepDir "plugins"
        $patchersRoot = Join-Path $bepDir "patchers"
        if (Test-Path -LiteralPath $pluginsRoot) {
            $otherFiles += Get-ChildItem -LiteralPath $pluginsRoot -Recurse -File -ErrorAction SilentlyContinue
        }
        if (Test-Path -LiteralPath $patchersRoot) {
            $otherFiles += Get-ChildItem -LiteralPath $patchersRoot -Recurse -File -ErrorAction SilentlyContinue
        }

        if ($otherFiles.Count -gt 0) {
            Write-Warn "检测到 BepInEx 中仍有 $($otherFiles.Count) 个其他 Mod 文件，已自动保留 BepInEx 框架，不影响其他 Mod。"
        } else {
            $shouldRemoveBep = $false
            if ($NonInteractive) {
                $shouldRemoveBep = [bool]$RemoveBepInEx
            } else {
                Write-Host ""
                $ans = Read-Host "当前没有其他 BepInEx Mod，是否一并卸载 BepInEx 框架以恢复纯净游戏目录？(Y/N，默认 Y)"
                if ([string]::IsNullOrWhiteSpace($ans) -or $ans -match '^[Yy]$') {
                    $shouldRemoveBep = $true
                }
            }

            if ($shouldRemoveBep) {
                Write-Step "正在安全移除 BepInEx 框架（仅删除白名单文件，绝不动游戏原版文件与存档）..."
                $bepWhitelist = @(
                    "BepInEx",
                    "winhttp.dll",
                    "doorstop_config.ini",
                    ".doorstop_version",
                    "steam_appid.txt",
                    "changelog.txt",
                    "libdoorstop.dylib",
                    "libdoorstop.so",
                    "run_bepinex.sh"
                )
                foreach ($rel in $bepWhitelist) {
                    $full = Join-Path $targetDir $rel
                    if (Test-Path -LiteralPath $full) {
                        Remove-Item -LiteralPath $full -Recurse -Force
                        Write-Host "     已删除：$rel" -ForegroundColor Gray
                    }
                }
                Write-Ok "BepInEx 框架已彻底移除，游戏目录已恢复纯净状态！"
            } else {
                Write-Ok "已保留 BepInEx 框架。"
            }
        }
    }

    Write-Host ""
    Write-Ok "卸载流程完成！你的存档及所有原版游戏文件均完好无损。"
}

switch ($Action) {
    "Install" { Invoke-Install }
    "Uninstall" { Invoke-Uninstall }
    "BackupSave" {
        Write-Header "《空洞骑士：丝之歌》存档一键备份"
        Backup-SilksongSaves | Out-Null
    }
}
