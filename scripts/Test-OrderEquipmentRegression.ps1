param([string]$ResultPath)

$ErrorActionPreference='Stop'
$repositoryRoot=Split-Path $PSScriptRoot -Parent
if (-not $ResultPath) { $ResultPath=Join-Path $repositoryRoot 'artifacts/offline-tests/2026-10-15/equipment-regressions.json' }
$fixtureRoot=Join-Path ([IO.Path]::GetTempPath()) ('bko-equipment-test-'+[guid]::NewGuid().ToString('N'))
$fixtureData=Join-Path $fixtureRoot 'Bannerlord.KnighthoodOrders/_Module/ModuleData'
$fixtureScripts=Join-Path $fixtureRoot 'scripts'
[void](New-Item -ItemType Directory -Path $fixtureData,$fixtureScripts)
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Test-OrderEquipment.ps1') -Destination $fixtureScripts
Copy-Item -LiteralPath (Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/_Module/SubModule.xml') -Destination (Join-Path $fixtureRoot 'Bannerlord.KnighthoodOrders/_Module/SubModule.xml')
$results=[Collections.Generic.List[object]]::new()

function Test-NegativeFixture([string]$Id,[string]$Expected,[scriptblock]$Mutation) {
    foreach ($name in @('bko_items.xml','bko_crafting_pieces.xml','bko_weapon_descriptions.xslt','spnpccharacters.xml','knighthood_orders.xml')) {
        Copy-Item -LiteralPath (Join-Path $repositoryRoot "Bannerlord.KnighthoodOrders/_Module/ModuleData/$name") -Destination $fixtureData -Force
    }
    & $Mutation
    $caught=''
    try { & (Join-Path $fixtureScripts 'Test-OrderEquipment.ps1') | Out-Null }
    catch { $caught=$_.Exception.Message }
    $passed=$caught -match $Expected
    $results.Add([pscustomobject]@{ Id=$Id; Passed=$passed; ExpectedDiagnostic=$Expected; ActualDiagnostic=$caught })
    Write-Output "$(if($passed){'PASS'}else{'FAIL'}) negative fixture: $Id"
}

Test-NegativeFixture 'missing_template_membership' 'not admitted|rejected by template' {
    $path=Join-Path $fixtureData 'bko_crafting_pieces.xml'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    $node=$document.SelectSingleNode("/CraftingPieces/CraftingPiece[@id='bko_dune_wind_javelin_blade']/CraftingTemplates")
    [void]$node.ParentNode.RemoveChild($node); $document.Save($path)
}
Test-NegativeFixture 'missing_weapon_description_membership' 'No weapon description accepts' {
    $path=Join-Path $fixtureData 'bko_weapon_descriptions.xslt'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    $ns=[Xml.XmlNamespaceManager]::new($document.NameTable); $ns.AddNamespace('xsl','http://www.w3.org/1999/XSL/Transform')
    foreach($node in @($document.SelectNodes('//xsl:template[contains(@match,"AvailablePieces")]',$ns))) {
        [void]$node.ParentNode.RemoveChild($node)
    }
    $document.Save($path)
}
Test-NegativeFixture 'silver_wolf_without_signature' 'silver_wolf_knight.*no exclusive weapon' {
    $path=Join-Path $fixtureData 'spnpccharacters.xml'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    foreach ($slot in $document.SelectNodes("/NPCCharacters/NPCCharacter[@id='silver_wolf_knight']/Equipments/EquipmentRoster/equipment[starts-with(@slot,'Item')]")) {
        $slot.SetAttribute('id','Item.sturgia_axe_5_t5')
    }
    $document.Save($path)
}
Test-NegativeFixture 'duplicate_equipment_set' 'exactly one equipment set' {
    $path=Join-Path $fixtureData 'spnpccharacters.xml'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    $sets=$document.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='wild_hunt_knight']/Equipments")
    [void]$sets.AppendChild($sets.FirstChild.CloneNode($true)); $document.Save($path)
}
Test-NegativeFixture 'empty_ammunition_stack' 'no ammunition stack' {
    $path=Join-Path $fixtureData 'bko_items.xml'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    $document.SelectSingleNode("/Items/Item[@id='bko_iron_rose_bolts']/ItemComponent/Weapon").SetAttribute('stack_amount','0')
    $document.Save($path)
}
Test-NegativeFixture 'missing_helmet_definition' 'non-exclusive/absent|Unknown equipment' {
    $path=Join-Path $fixtureData 'bko_items.xml'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    $node=$document.SelectSingleNode("/Items/Item[@id='bko_sea_drake_helmet']")
    [void]$node.ParentNode.RemoveChild($node); $document.Save($path)
}
Test-NegativeFixture 'unwanted_other_mod_mutation' 'changed pre-existing' {
    $path=Join-Path $fixtureData 'bko_weapon_descriptions.xslt'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    $node=$document.CreateElement('xsl','template','http://www.w3.org/1999/XSL/Transform')
    $node.SetAttribute('match',"AvailablePiece[@id='external_equipment_test_piece']")
    [void]$document.DocumentElement.AppendChild($node); $document.Save($path)
}
Test-NegativeFixture 'resale_value_regression' 'Unexpected value/merchandise' {
    $path=Join-Path $fixtureData 'bko_items.xml'
    $document=[xml](Get-Content -LiteralPath $path -Raw)
    $document.SelectSingleNode("/Items/Item[@id='bko_sea_drake_helmet']").SetAttribute('value','1000')
    $document.Save($path)
}

[void](New-Item -ItemType Directory -Path (Split-Path $ResultPath) -Force)
ConvertTo-Json -InputObject @($results.ToArray()) -Depth 4 | Set-Content -LiteralPath $ResultPath -Encoding utf8
if (@($results | Where-Object { -not $_.Passed }).Count -gt 0) { exit 1 }
exit 0
