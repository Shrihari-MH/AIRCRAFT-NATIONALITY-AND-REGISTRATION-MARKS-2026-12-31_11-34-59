Set-Location "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS"
$content = Get-Content "Assets/Scenes/AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity"

$currentId = ""
$currentType = ""
$goNames = @{}
$goTransform = @{}
$transformFather = @{}
$transformGo = @{}

for ($i = 0; $i -lt $content.Length; $i++) {
    $line = $content[$i]
    if ($line -match "^--- !u!(\d+) &(\d+)") {
        $currentType = $matches[1]
        $currentId = $matches[2]
    }
    elseif ($currentType -eq "1" -and $line -match "^\s+m_Name:\s*(.*)$") {
        $goNames[$currentId] = $matches[1]
    }
    elseif (($currentType -eq "4" -or $currentType -eq "224") -and $line -match "^\s+m_GameObject:\s*\{fileID:\s*(\d+)\}") {
        $transformGo[$currentId] = $matches[1]
        $goTransform[$matches[1]] = $currentId
    }
    elseif (($currentType -eq "4" -or $currentType -eq "224") -and $line -match "^\s+m_Father:\s*\{fileID:\s*(\d+)\}") {
        $transformFather[$currentId] = $matches[1]
    }
}

function Get-Path($goId) {
    $path = $goNames[$goId]
    $tId = $goTransform[$goId]
    while ($tId -and $transformFather[$tId] -and $transformFather[$tId] -ne "0") {
        $fatherTId = $transformFather[$tId]
        $fatherGoId = $transformGo[$fatherTId]
        if ($fatherGoId) {
            $path = "$($goNames[$fatherGoId])/$path"
            $tId = $fatherTId
        } else {
            break
        }
    }
    return $path
}

Write-Host "=== SLIDE 8 CHILDREN ==="
foreach ($id in $goNames.Keys) {
    $p = Get-Path $id
    if ($p -match "Slide8") {
        Write-Host "$id : $($goNames[$id]) -> $p"
    }
}

Write-Host "=== ANY OTHER VO_text OR Live_anim OR ANIMATOR IN SCENE ==="
foreach ($id in $goNames.Keys) {
    $name = $goNames[$id]
    if ($name -match "VO|Live|anim|Extro|Closing") {
        $p = Get-Path $id
        Write-Host "$id : $name -> $p"
    }
}
