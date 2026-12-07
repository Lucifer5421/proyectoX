<#
.SYNOPSIS
    Prueba de concurrencia del motor de pujas.

.DESCRIPTION
    Varios postores ofertan el mismo monto sobre la misma subasta en el mismo instante.
    El control de concurrencia bloquea la fila de la subasta con SELECT ... FOR UPDATE,
    asi que una sola oferta por ronda tiene que ser aceptada y las demas rechazadas
    (409 o 422), sin que ningun saldo quede retenido de mas.

    El script crea sus propios postores (jugadores nuevos con oro recargado), asi no
    depende de quien lidera cada subasta en ese momento. No borra ni modifica nada que
    ya exista: solo registra usuarios de prueba, les recarga oro y oferta.

    Requisitos: la API corriendo y la base sembrada. Desde la raiz de subastaya/:

        powershell -ExecutionPolicy Bypass -File scripts/prueba-concurrencia.ps1

.PARAMETER Api
    URL base de la API.

.PARAMETER SubastaId
    Subasta sobre la que se oferta. Si no se indica, se usa la subasta activa que cierra
    mas tarde, para que no venza en medio de la prueba.

.PARAMETER Postores
    Cantidad de postores que ofertan a la vez en cada ronda.

.PARAMETER Rondas
    Maximo de rondas. La prueba termina en cuanto una ronda produce un rechazo.
#>
param(
    [string] $Api = 'http://127.0.0.1:5093/api/v1',
    [int] $SubastaId = 0,
    [ValidateRange(2, 20)] [int] $Postores = 5,
    [ValidateRange(1, 20)] [int] $Rondas = 5
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$invariante = [System.Globalization.CultureInfo]::InvariantCulture

function Invocar([string] $Metodo, [string] $Ruta, $Cuerpo = $null, [string] $Token = $null) {
    $parametros = @{ Method = $Metodo; Uri = "$Api$Ruta"; ContentType = 'application/json' }
    if ($Cuerpo) { $parametros.Body = ($Cuerpo | ConvertTo-Json -Compress) }
    if ($Token) { $parametros.Headers = @{ Authorization = "Bearer $Token" } }
    Invoke-RestMethod @parametros
}

# ---------- 1. Subasta ----------
try {
    if ($SubastaId -eq 0) {
        $activas = (Invocar GET '/auctions?estado=activa&tamano=100').items |
            Where-Object { [datetime]$_.fechaFin -gt (Get-Date).AddMinutes(2) } |
            Sort-Object { [datetime]$_.fechaFin } -Descending
        if (-not $activas) {
            throw 'No hay ninguna subasta activa con mas de 2 minutos por delante. Volve a sembrar la base.'
        }
        $SubastaId = $activas[0].id
    }
    $subasta = Invocar GET "/auctions/$SubastaId"
}
catch {
    Write-Host "No se pudo leer la subasta: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Verifica que la API este corriendo en $Api."
    exit 1
}
Write-Host "Subasta $SubastaId - $($subasta.nombreItem) (estado: $($subasta.estado))"

# ---------- 2. Postores de prueba ----------
# Cada ejecucion usa un sufijo distinto, asi se puede repetir sin chocar con los
# emails ni los nombres de personaje de una corrida anterior.
$sufijo = [guid]::NewGuid().ToString('N').Substring(0, 6)
$password = 'Prueba1234'
$postoresCreados = @()

for ($n = 1; $n -le $Postores; $n++) {
    $email = "concurrencia-$sufijo-$n@prueba.com"
    $nombre = "prueba-$sufijo-$n"
    Invocar POST '/users' @{
        email = $email; password = $password
        nombre = "Postor de prueba $n"; nombrePersonaje = $nombre
        nivel = 60; clase = 'Guerrero'
    } | Out-Null
    $sesion = Invocar POST '/auth/sessions' @{ email = $email; password = $password }
    # Alcanza para varias rondas aunque la subasta ya este alta.
    Invocar POST '/wallets/me/deposits' @{ monto = 10000000 } $sesion.token | Out-Null
    $postoresCreados += [pscustomobject]@{ Nombre = $sesion.usuario.nombrePersonaje; Token = $sesion.token }
}
Write-Host "$Postores postores de prueba creados, con oro recargado."

# ---------- 3. Rondas ----------
$cliente = New-Object System.Net.Http.HttpClient
$huboRechazo = $false
$aceptacionDoble = $false

for ($ronda = 1; $ronda -le $Rondas -and -not $huboRechazo; $ronda++) {
    $detalle = Invocar GET "/auctions/$SubastaId"
    # El modelo 2.1 no guarda el incremento minimo: la regla es +0.01 sobre la oferta actual.
    $monto = [decimal]$detalle.precioActual + 0.01m
    $cuerpo = '{"monto":' + $monto.ToString($invariante) + '}'

    # El lider actual no puede volver a ofertar: quedaria rechazado por esa regla y no
    # por la concurrencia, que es lo que se quiere medir.
    $participantes = $postoresCreados | Where-Object { $_.Nombre -ne $detalle.nombreGanadorActual }

    # Todas las peticiones se arman antes y se disparan juntas, para que lleguen al
    # servidor en el mismo instante y compitan por la misma fila de subasta.
    $peticiones = foreach ($p in $participantes) {
        $mensaje = New-Object System.Net.Http.HttpRequestMessage ([System.Net.Http.HttpMethod]::Post), "$Api/auctions/$SubastaId/bids"
        $mensaje.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue 'Bearer', $p.Token
        $mensaje.Content = New-Object System.Net.Http.StringContent $cuerpo, ([System.Text.Encoding]::UTF8), 'application/json'
        [pscustomobject]@{ Postor = $p.Nombre; Mensaje = $mensaje }
    }
    $tareas = foreach ($pet in $peticiones) { $cliente.SendAsync($pet.Mensaje) }
    [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$tareas)

    Write-Host ""
    Write-Host ("Ronda {0} - {1} ofertas simultaneas de {2} oro" -f $ronda, $peticiones.Count, $monto.ToString('N2', $invariante))
    $aceptadas = 0
    for ($i = 0; $i -lt $tareas.Count; $i++) {
        $respuesta = $tareas[$i].Result
        $codigo = [int]$respuesta.StatusCode
        $texto = $respuesta.Content.ReadAsStringAsync().Result
        $color = switch ($codigo) { 201 { 'Green' } 409 { 'Yellow' } 422 { 'Yellow' } default { 'Gray' } }
        Write-Host ("  {0,-22} {1}  {2}" -f $peticiones[$i].Postor, $codigo, $texto) -ForegroundColor $color
        if ($codigo -eq 409 -or $codigo -eq 422) { $huboRechazo = $true }
        if ($codigo -eq 201) { $aceptadas++ }
    }

    # Es el error que la prueba busca: dos ofertas iguales aceptadas a la vez significan
    # dos postores con oro retenido por la misma subasta.
    if ($aceptadas -gt 1) { $aceptacionDoble = $true; break }
}
$cliente.Dispose()

# ---------- 4. Resultado ----------
Write-Host ""
if ($aceptacionDoble) {
    Write-Host "FALLA: en una misma ronda se aceptaron $aceptadas ofertas. El control de concurrencia no funciono." -ForegroundColor Red
    exit 1
}
elseif ($huboRechazo) {
    Write-Host 'OK: las ofertas simultaneas se rechazaron y solo una por ronda fue aceptada.' -ForegroundColor Green
    Write-Host 'Verificacion en la base: solo hay una puja activa por ronda en la tabla puja.'
    exit 0
}
else {
    Write-Host 'Ninguna ronda produjo un rechazo: las ofertas no llegaron a superponerse.' -ForegroundColor Yellow
    Write-Host 'Volve a ejecutar la prueba o aumenta -Postores (por ejemplo, -Postores 10).'
    exit 2
}
