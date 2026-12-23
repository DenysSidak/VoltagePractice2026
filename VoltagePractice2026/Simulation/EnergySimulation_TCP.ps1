# Local ModRSsim2 test-data feeder. Writes only to 127.0.0.1:502.
# Disable ModRSsim2 animation before running. Stop with Ctrl+C.
$ErrorActionPreference = 'Stop'
$port = 502
$unitId = 1
$addresses = @(200, 240, 280, 320, 360, 400)
$names = @('UZE', 'Solar', 'Network', 'Solar2', 'Capacitor', 'Consumption')
$baseP = @(3.0, -16.0, 0.0, -12.0, 0.25, 40.0)
$ampP = @(0.5, 2.0, 0.0, 1.5, 0.05, 3.0)
$period = @(43.0, 55.0, 60.0, 71.0, 39.0, 48.0)
$phase = @(0.4, 1.1, 0.0, 2.1, 0.8, 2.7)
$baseQ = @(0.8, 1.5, 0.0, 1.1, -5.0, 12.0)
$ampQ = @(0.15, 0.3, 0.0, 0.25, 0.4, 1.4)
$received = [double[]]@(1000,1150,1300,1450,1600,1750)
$delivered = [double[]]@(500,600,700,800,900,1000)
$p = [double[]]@(0,0,0,0,0,0)
$q = [double[]]@(0,0,0,0,0,0)
$transaction = 0
$clock = [System.Diagnostics.Stopwatch]::StartNew()
$last = 0.0

function Add-Word([System.Collections.Generic.List[byte]]$bytes, [int]$word) {
    $bytes.Add([byte](($word -shr 8) -band 255))
    $bytes.Add([byte]($word -band 255))
}

function Read-Exact([System.IO.Stream]$stream, [int]$count) {
    $buffer = New-Object byte[] $count
    $offset = 0
    while ($offset -lt $count) {
        $n = $stream.Read($buffer, $offset, $count - $offset)
        if ($n -eq 0) { throw 'Modbus server closed the connection.' }
        $offset += $n
    }
    return ,$buffer
}

function Write-Node([System.IO.Stream]$stream, [int]$id, [int]$address, [double[]]$values) {
    if ($values.Count -ne 16) { throw 'Expected 16 floats.' }
    $packet = New-Object 'System.Collections.Generic.List[byte]'
    Add-Word $packet $id
    Add-Word $packet 0
    Add-Word $packet 71
    $packet.Add([byte]$unitId)
    $packet.Add([byte]16)
    Add-Word $packet $address
    Add-Word $packet 32
    $packet.Add([byte]64)
    foreach ($v in $values) {
        $raw = [BitConverter]::GetBytes([single]$v)
        if ([BitConverter]::IsLittleEndian) { [Array]::Reverse($raw) }
        $packet.AddRange([byte[]]$raw)
    }
    $request = $packet.ToArray()
    $stream.Write($request, 0, $request.Length)
    $header = Read-Exact $stream 7
    $length = ([int]$header[4] * 256) + [int]$header[5]
    if ($length -lt 2 -or $length -gt 254) { throw 'Invalid Modbus response length.' }
    $response = Read-Exact $stream ($length - 1)
    if ($response[0] -eq 144) { throw "Modbus exception code $($response[1]) at address $address." }
    if ($response.Length -ne 5 -or $response[0] -ne 16 -or
        (([int]$header[0] * 256 + [int]$header[1]) -ne $id) -or
        $header[2] -ne 0 -or $header[3] -ne 0 -or $header[6] -ne $unitId -or
        (([int]$response[1] * 256 + [int]$response[2]) -ne $address) -or
        $response[3] -ne 0 -or $response[4] -ne 32) {
        throw "Unexpected Modbus response at address $address."
    }
}

Write-Host 'SIMULATED DATA - local ModRSsim2 only. Press Ctrl+C to stop.'
while ($true) {
    $t = $clock.Elapsed.TotalSeconds
    $dt = [Math]::Max(0, $t - $last) / 3600.0
    $last = $t
    $va = 230 + 2 * [Math]::Sin($t / 19) + 0.6 * [Math]::Sin($t / 3)
    $vb = 229.5 + 2 * [Math]::Sin($t / 19) + 0.5 * [Math]::Sin($t / 4 + 1)
    $vc = 230.5 + 2 * [Math]::Sin($t / 19) + 0.5 * [Math]::Sin($t / 5 + 2)
    $hz = 50 + 0.035 * [Math]::Sin($t / 13) + 0.01 * [Math]::Sin($t / 4)
    for ($i = 0; $i -lt 6; $i++) {
        if ($i -eq 2) { continue }
        $p[$i] = $baseP[$i] + $ampP[$i] * [Math]::Sin(2 * [Math]::PI * $t / $period[$i] + $phase[$i])
        $q[$i] = $baseQ[$i] + $ampQ[$i] * [Math]::Sin(2 * [Math]::PI * $t / ($period[$i] + 9) + $phase[$i])
    }
    $p[2] = $p[0] + $p[1] + $p[3] + $p[4] + $p[5]
    $q[2] = $q[0] + $q[1] + $q[3] + $q[4] + $q[5]
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $client.Connect('127.0.0.1', $port)
        $stream = $client.GetStream()
        $stream.ReadTimeout = 3000
        $stream.WriteTimeout = 3000
        for ($i = 0; $i -lt 6; $i++) {
            $s = [Math]::Sqrt($p[$i] * $p[$i] + $q[$i] * $q[$i])
            $pf = 0.0
            if ($s -gt 0) { $pf = [Math]::Abs($p[$i]) / $s }
            if ($p[$i] -ge 0) { $received[$i] += $p[$i] * $dt }
            else { $delivered[$i] -= $p[$i] * $dt }
            $values = [double[]]@(
                ($s * 1000 / (3 * $va)),
                ($s * 1000 / (3 * $vb)),
                ($s * 1000 / (3 * $vc)),
                [Math]::Sqrt($va * $va + $vb * $vb + $va * $vb),
                [Math]::Sqrt($vb * $vb + $vc * $vc + $vb * $vc),
                [Math]::Sqrt($vc * $vc + $va * $va + $vc * $va),
                $va, $vb, $vc, $p[$i], $q[$i], $s, $pf, $hz, $received[$i], $delivered[$i]
            )
            $transaction = ($transaction + 1) % 65536
            Write-Node $stream $transaction $addresses[$i] $values
        }
        Write-Host ('{0:HH:mm:ss} | Network: {1:F3} kW | Frequency: {2:F4} Hz | 6 blocks written' -f (Get-Date), $p[2], $hz)
    }
    catch {
        Write-Warning $_.Exception.Message
    }
    finally {
        $client.Dispose()
    }
    Start-Sleep -Milliseconds 1000
}
