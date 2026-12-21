# Takes the README banner (images/banner.png, 1280 x 640) from the running app's home page with headless Edge.
# Without location access the app shows Esbjerg. The tides come from the live services, so the script drives
# Edge over its DevTools protocol and waits until the tide chart is on the page before taking the picture.
# Start the app first:  dotnet run --project src/TideWatch
# Then run with Windows PowerShell:  powershell -File tools\make-banner.ps1
param(
    [string]$Url = "http://localhost:5262/",
    [string]$Out = (Join-Path $PSScriptRoot "..\images\banner.png"),
    [string]$Edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    [int]$Port = 9333,
    [int]$TimeoutSeconds = 60
)

$ErrorActionPreference = 'Stop'
$Out = [System.IO.Path]::GetFullPath($Out)
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$work = Join-Path ([System.IO.Path]::GetTempPath()) ("tidewatch-banner-" + [guid]::NewGuid())
New-Item -ItemType Directory -Force $work | Out-Null

$edgeProcess = Start-Process $Edge -PassThru -ArgumentList @(
    '--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1', '--window-size=1280,640',
    "--user-data-dir=$work\profile", "--remote-debugging-port=$Port", $Url)

try {
    $target = $null
    for ($i = 0; $i -lt 50 -and -not $target; $i++) {
        Start-Sleep -Milliseconds 200
        try { $target = (Invoke-RestMethod "http://127.0.0.1:$Port/json") | Where-Object type -eq 'page' | Select-Object -First 1 } catch { }
    }
    if (-not $target) { throw "Edge did not start its DevTools endpoint on port $Port" }

    $socket = New-Object System.Net.WebSockets.ClientWebSocket
    $socket.ConnectAsync([Uri]$target.webSocketDebuggerUrl, [Threading.CancellationToken]::None).Wait()
    $script:id = 0

    function Send-Cdp([string]$method, [hashtable]$params = @{}) {
        $script:id++
        $json = @{ id = $script:id; method = $method; params = $params } | ConvertTo-Json -Compress -Depth 5
        $bytes = [Text.Encoding]::UTF8.GetBytes($json)
        $socket.SendAsync([ArraySegment[byte]]$bytes, 'Text', $true, [Threading.CancellationToken]::None).Wait()
        $buffer = New-Object byte[] 1048576
        while ($true) {
            $stream = New-Object System.IO.MemoryStream
            do {
                $result = $socket.ReceiveAsync([ArraySegment[byte]]$buffer, [Threading.CancellationToken]::None).Result
                $stream.Write($buffer, 0, $result.Count)
            } while (-not $result.EndOfMessage)
            $reply = [Text.Encoding]::UTF8.GetString($stream.ToArray()) | ConvertFrom-Json
            if ($reply.id -eq $script:id) { return $reply.result }
        }
    }

    Send-Cdp 'Emulation.setDeviceMetricsOverride' @{ width = 1280; height = 640; deviceScaleFactor = 1; mobile = $false } | Out-Null

    # Wait for the tide chart and the current weather, then a moment more for the page to settle.
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        Start-Sleep -Seconds 1
        $ready = (Send-Cdp 'Runtime.evaluate' @{ expression = "!!document.querySelector('svg.chart') && !!document.querySelector('.weather-now')"; returnByValue = $true }).result.value
    } until ($ready -or (Get-Date) -gt $deadline)
    if (-not $ready) { throw "The tide chart did not appear within $TimeoutSeconds s - is the app running at $Url?" }
    Start-Sleep -Seconds 2
    # Blazor focuses the page title after navigation; hide the focus ring.
    Send-Cdp 'Runtime.evaluate' @{ expression = 'document.activeElement && document.activeElement.blur()' } | Out-Null

    $shot = Send-Cdp 'Page.captureScreenshot' @{ format = 'png' }
    [IO.File]::WriteAllBytes($Out, [Convert]::FromBase64String($shot.data))
    Write-Host "Wrote $Out"
}
finally {
    if ($socket) { $socket.Dispose() }
    Stop-Process -Id $edgeProcess.Id -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
