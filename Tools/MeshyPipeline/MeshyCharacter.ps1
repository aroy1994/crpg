<#
.SYNOPSIS
  Meshy API v2 steps for one character (docs/art/meshy-pipeline.md, step 2).
  Two routes: a downloaded GLB (Remesh -> Resize -> Rigging), or reference pictures (-Images: Multi-Image to 3D ->
  Rigging). New characters use the pictures route (owner decision, 2026-12-13).

.DESCRIPTION
  Web-made Meshy models are not API tasks (GET /openapi/v2/tasks lists none of them, and Remesh/Resize/Rigging only
  take API task IDs), so the input is a GLB downloaded from meshy.ai, sent as a data URI (at most 100 MB).

    1. Remesh   (5 credits): model_url = the GLB as a data URI, triangles, -Polycount faces, GLB out.
    2. Resize   (1 credit):  the Remesh task, -Height metres tall, origin at the bottom (the feet).
    3. Rigging  (5 credits): the Resize task, biped, -Skeleton bone names (mixamo), fingers on, -Height metres.

  With -Images (1 to 4 pictures, front first, then side/back; PNG, JPG or WebP, at most 20 MB each):
    1. Multi-Image to 3D (30 credits): latest model, remeshed to -Polycount triangles, -Pose (t-pose), textured
       from the pictures with texture_model meshy-n1 (2K base color), GLB out.
    2. Rigging (5 credits) on that task. Exact height and feet at the origin are set by the Blender step.

  Everything is saved to Tools/Meshy/npc/<Slug>/ (git-ignored): the three GLBs, the rigged FBX, Meshy's walk and run
  clips, and tasks.json (task IDs, credits per call, balance before and after, times). Meshy deletes API results
  after 3 days, so the downloads are the only copy.

  The API key comes from MESHY_API_KEY (process, then user, then machine scope). It is never printed or saved.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Tools/MeshyPipeline/MeshyCharacter.ps1 -Slug matthias-rook -DryRun
  powershell -ExecutionPolicy Bypass -File Tools/MeshyPipeline/MeshyCharacter.ps1 -Slug matthias-rook
  powershell -ExecutionPolicy Bypass -File Tools/MeshyPipeline/MeshyCharacter.ps1 -Slug matthias-rook `
      -Images refs/matthias-rook-front.png,refs/matthias-rook-side.png,refs/matthias-rook-back.png
  (relative -Images paths are read from Tools/Meshy/npc/<Slug>/)
#>
param(
    [Parameter(Mandatory = $true)][string]$Slug,
    [string]$Source,                     # default: Tools/Meshy/_incoming/<Slug>.glb
    [string[]]$Images,                   # reference pictures instead of a GLB (generate through the API)
    [ValidateSet("t-pose", "a-pose")][string]$Pose = "t-pose",
    [int]$Polycount = 20000,
    [double]$Height = 1.8,
    [string]$Skeleton = "mixamo",
    [switch]$NoFingers,
    [switch]$DryRun                      # check the file, the key and the balance; spend nothing
)

$ErrorActionPreference = "Stop"
$Api = "https://api.meshy.ai/openapi/v2"
$Repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$Out = Join-Path $Repo "Tools\Meshy\npc\$Slug"
if (-not $Source) { $Source = Join-Path $Repo "Tools\Meshy\_incoming\$Slug.glb" }

$key = $env:MESHY_API_KEY
if (-not $key) { $key = [Environment]::GetEnvironmentVariable("MESHY_API_KEY", "User") }
if (-not $key) { $key = [Environment]::GetEnvironmentVariable("MESHY_API_KEY", "Machine") }
if (-not $key) { throw "MESHY_API_KEY is not set." }
$headers = @{ Authorization = "Bearer $key" }
Remove-Variable key

function Get-Balance {
    (Invoke-RestMethod -Uri "$Api/balance" -Headers $headers -Method Get).balance
}

function Read-Error($err) {
    if ($err.ErrorDetails -and $err.ErrorDetails.Message) { return $err.ErrorDetails.Message }
    return $err.Exception.Message
}

function New-Task([string]$endpoint, [hashtable]$body) {
    $json = $body | ConvertTo-Json -Depth 6 -Compress
    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri "$Api/$endpoint" -Headers $headers -Method Post `
            -ContentType "application/json" -Body ([Text.Encoding]::UTF8.GetBytes($json))
    } catch {
        throw "POST $endpoint failed: $(Read-Error $_)"
    }
    return ($response.Content | ConvertFrom-Json)
}

function Wait-Task($task) {
    $started = Get-Date
    while ($task.status -in @("PENDING", "IN_PROGRESS")) {
        if (((Get-Date) - $started).TotalMinutes -gt 40) { throw "Task $($task.id) still $($task.status) after 40 minutes." }
        Start-Sleep -Seconds 5
        $task = Invoke-RestMethod -Uri "$Api/tasks/$($task.id)" -Headers $headers -Method Get
        Write-Host ("  {0} {1} {2}%" -f $task.type, $task.status, $task.progress)
    }
    if ($task.status -ne "SUCCEEDED") {
        $why = if ($task.task_error) { "$($task.task_error.type) $($task.task_error.code): $($task.task_error.message)" } else { "no error given" }
        throw "Task $($task.id) ($($task.type)) ended $($task.status): $why"
    }
    return $task
}

function Save-Url([string]$url, [string]$name) {
    if (-not $url) { return $null }
    $path = Join-Path $Out $name
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $path
    Write-Host "  saved $name ($([math]::Round((Get-Item $path).Length / 1MB, 1)) MB)"
    return $name
}

function Step([string]$name, [string]$endpoint, [hashtable]$body) {
    $before = Get-Balance
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "$name ..."
    $task = Wait-Task (New-Task $endpoint $body)
    $after = Get-Balance
    $record = [ordered]@{
        step = $name; task_id = $task.id; type = $task.type
        consumed_credits = $task.consumed_credits; balance_before = $before; balance_after = $after
        seconds = [math]::Round($clock.Elapsed.TotalSeconds); expires_at = $task.expires_at
    }
    Write-Host ("  {0}: task {1}, {2} credits (balance {3} -> {4}), {5} s" -f $name, $task.id, $task.consumed_credits, $before, $after, $record.seconds)
    return @{ task = $task; record = $record }
}

# ---- Checks before spending anything ----
# "-File" passes a comma list as one string, so split it here.
$Images = @($Images | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$generate = $Images.Count -gt 0
$imageUris = @()
$bytes = $null
if ($generate) {
    if ($Images.Count -gt 4) { throw "At most 4 pictures (front first)." }
    $mimes = @{ ".png" = "image/png"; ".jpg" = "image/jpeg"; ".jpeg" = "image/jpeg"; ".webp" = "image/webp" }
    foreach ($img in $Images) {
        $path = if ([IO.Path]::IsPathRooted($img)) { $img } else { Join-Path $Out $img }
        if (-not (Test-Path $path)) { throw "No picture at $path." }
        $mime = $mimes[[IO.Path]::GetExtension($path).ToLowerInvariant()]
        if (-not $mime) { throw "$path must be PNG, JPG or WebP." }
        $imgBytes = [IO.File]::ReadAllBytes((Resolve-Path $path))
        if ($imgBytes.Length -gt 20MB) { throw "$path is over 20 MB." }
        $imageUris += "data:$mime;base64," + [Convert]::ToBase64String($imgBytes)
        Write-Host ("Picture: {0} ({1:N1} MB)" -f $path, ($imgBytes.Length / 1MB))
    }
    $Source = ($Images -join ", ")
    $need = 35
    $plan = "Multi-Image to 3D 30, Rigging 5"
} else {
if (-not (Test-Path $Source)) {
    throw "No source GLB at $Source. Download the model from meshy.ai (GLB, with textures) and save it there."
}
$bytes = [IO.File]::ReadAllBytes((Resolve-Path $Source))
$magic = [Text.Encoding]::ASCII.GetString($bytes, 0, 4)
if ($magic -ne "glTF") { throw "$Source is not a binary glTF (GLB) file." }
$dataUriLength = 37 + [math]::Ceiling($bytes.Length / 3) * 4
Write-Host ("Source: {0} ({1:N1} MB; data URI {2:N1} MB)" -f $Source, ($bytes.Length / 1MB), ($dataUriLength / 1MB))
if ($dataUriLength -gt 100MB) {
    throw "The GLB is too big to send as a data URI (100 MB). Reduce it first: blender --background --python Tools/Blender/build_meshy_character.py is for rigged files; for a raw one, decimate to about 300k faces in Blender and export GLB with textures."
}
$need = 11
$plan = "Remesh 5, Resize 1, Rigging 5"
}
$balance = Get-Balance
Write-Host "Balance: $balance credits (this run needs about ${need}: $plan)"
if ($balance -lt $need) { throw "Not enough credits." }
if ($DryRun) { Write-Host "Dry run: nothing sent."; exit 0 }

New-Item -ItemType Directory -Force -Path $Out | Out-Null
$log = [ordered]@{ slug = $Slug; source = $Source; source_mb = $(if ($bytes) { [math]::Round($bytes.Length / 1MB, 2) } else { $null })
    route = $(if ($generate) { "multi-image" } else { "glb" }); pose = $Pose; started = (Get-Date).ToString("s")
    polycount = $Polycount; height_m = $Height; skeleton = $Skeleton; balance_start = $balance; steps = @() }
$logPath = Join-Path $Out "tasks.json"
$total = [Diagnostics.Stopwatch]::StartNew()
try {
  if ($generate) {
    $gen = Step "generate" "multi-image-to-3d" @{
        image_urls = $imageUris; ai_model = "latest"; should_texture = $true; texture_model = "meshy-n1"
        should_remesh = $true; topology = "triangle"; target_polycount = $Polycount; pose_mode = $Pose
        target_formats = @("glb")
    }
    $imageUris = $null
    $gen.record.face_count = $gen.task.output.face_count
    $log.steps += $gen.record
    $gen.record.file = Save-Url $gen.task.output.model_urls.glb "01-generate.glb"
    Save-Url $gen.task.output.thumbnail_url "01-generate-thumb.png" | Out-Null
    $rigInput = $gen.task.id
  } else {
    $dataUri = "data:model/gltf-binary;base64," + [Convert]::ToBase64String($bytes)
    $bytes = $null

    $remesh = Step "remesh" "remesh" @{ model_url = $dataUri; topology = "triangle"; target_polycount = $Polycount; target_formats = @("glb") }
    $dataUri = $null
    $log.steps += $remesh.record
    $remesh.record.file = Save-Url $remesh.task.output.model_urls.glb "01-remesh.glb"

    $resize = Step "resize" "resize" @{ input_task_id = $remesh.task.id; resize_height = $Height; origin_at = "bottom" }
    $log.steps += $resize.record
    $resize.record.file = Save-Url $resize.task.output.model_urls.glb "02-resize.glb"
    $rigInput = $resize.task.id
  }

    $rigBody = @{ input_task_id = $rigInput; animation_type = "biped"; height_meters = $Height; skeleton_template = $Skeleton; include_fingers = (-not $NoFingers) }
    try {
        $rig = Step "rig" "rigging" $rigBody
    } catch {
        if ($NoFingers -or "$_" -notmatch "finger") { throw }
        Write-Host "  fingers refused ($_); rigging without them"
        $rigBody.include_fingers = $false
        $rig = Step "rig" "rigging" $rigBody
    }
    $log.steps += $rig.record
    $rig.record.file = Save-Url $rig.task.output.rigged_character_glb_url "03-rigged.glb"
    $rig.record.fbx = Save-Url $rig.task.output.rigged_character_fbx_url "03-rigged.fbx"
    $anims = $rig.task.output.basic_animations
    if ($anims) {
        Save-Url $anims.walking_fbx_url "meshy-walking.fbx" | Out-Null
        Save-Url $anims.running_fbx_url "meshy-running.fbx" | Out-Null
    }
} finally {
    $log.balance_end = Get-Balance
    $log.credits_used = $log.balance_start - $log.balance_end
    $log.minutes = [math]::Round($total.Elapsed.TotalMinutes, 1)
    $log | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 $logPath
    Write-Host "Credits used: $($log.credits_used) (balance $($log.balance_start) -> $($log.balance_end)), $($log.minutes) min. Log: $logPath"
}
