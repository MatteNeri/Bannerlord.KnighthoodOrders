param(
    [string]$GameDirectory = $env:BANNERLORD_GAME_DIR
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path $PSScriptRoot -Parent
$moduleData = Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/_Module/ModuleData'
if (-not $GameDirectory -or -not (Test-Path -LiteralPath $GameDirectory)) {
    throw 'Set BANNERLORD_GAME_DIR or pass -GameDirectory. Game files are read only.'
}
$nativeData = Join-Path $GameDirectory 'Modules/Native/ModuleData'
$failures = [System.Collections.Generic.List[string]]::new()

function Read-EquipmentXml([string]$Path) {
    $document = [System.Xml.XmlDocument]::new()
    $document.Load($Path)
    return ,$document
}

function Assert-Equipment([bool]$Condition, [string]$Message) {
    if (-not $Condition) { $failures.Add($Message) }
}

function Invoke-DescriptionsTransform([System.Xml.XmlDocument]$Document) {
    $result = [System.Xml.XmlDocument]::new()
    $reader = [System.Xml.XmlNodeReader]::new($Document)
    $writer = $result.CreateNavigator().AppendChild()
    try { $transform.Transform($reader, $writer) }
    finally { $writer.Close(); $reader.Close() }
    return ,$result
}

$items = Read-EquipmentXml (Join-Path $moduleData 'bko_items.xml')
$pieces = Read-EquipmentXml (Join-Path $moduleData 'bko_crafting_pieces.xml')
$troops = Read-EquipmentXml (Join-Path $moduleData 'spnpccharacters.xml')
$orders = Read-EquipmentXml (Join-Path $moduleData 'knighthood_orders.xml')
$templates = Read-EquipmentXml (Join-Path $nativeData 'crafting_templates.xml')
$descriptions = Read-EquipmentXml (Join-Path $nativeData 'weapon_descriptions.xml')
$nativePieces = Read-EquipmentXml (Join-Path $nativeData 'crafting_pieces.xml')
$registration = Read-EquipmentXml (Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/_Module/SubModule.xml')

# Use the actual native XML extension, not a reimplementation of the game's merger.
$transform = [System.Xml.Xsl.XslCompiledTransform]::new()
$transform.Load((Join-Path $moduleData 'bko_weapon_descriptions.xslt'))
$registeredTransform = $registration.SelectSingleNode("/Module/Xmls/XmlNode/XmlName[@id='WeaponDescriptions' and @path='bko_weapon_descriptions']")
Assert-Equipment ($null -ne $registeredTransform) 'The WeaponDescriptions transform is not registered.'

# A piece contributed by another mod must survive, and unrelated descriptions must be identical.
$contributed = $descriptions.CreateElement('AvailablePiece')
$contributed.SetAttribute('id', 'external_equipment_test_piece')
[void]$descriptions.SelectSingleNode("/WeaponDescriptions/WeaponDescription[@id='Javelin']/AvailablePieces").AppendChild($contributed)
$transformed = Invoke-DescriptionsTransform $descriptions
$twice = Invoke-DescriptionsTransform $transformed
Assert-Equipment ($twice.DocumentElement.OuterXml -eq $transformed.DocumentElement.OuterXml) 'The description transform is not idempotent.'
$restored = $transformed.CloneNode($true)
foreach ($node in @($restored.SelectNodes("//AvailablePiece[starts-with(@id,'bko_')]"))) {
    [void]$node.ParentNode.RemoveChild($node)
}
Assert-Equipment ($restored.DocumentElement.OuterXml -eq $descriptions.DocumentElement.OuterXml) 'The transform changed pre-existing descriptions, flags, attributes or pieces.'

$pieceIndex = @{}
foreach ($piece in $nativePieces.SelectNodes('/CraftingPieces/CraftingPiece')) { $pieceIndex[$piece.id] = $piece }
foreach ($piece in $pieces.SelectNodes('/CraftingPieces/CraftingPiece')) {
    Assert-Equipment ($piece.is_hidden -eq 'true') "BKO piece '$($piece.id)' is exposed in the ordinary designer."
    Assert-Equipment ($null -ne $piece.SelectSingleNode('CraftingTemplates/CraftingTemplate')) "BKO piece '$($piece.id)' has no template membership."
    $pieceIndex[$piece.id] = $piece
}

$rewardItemIds = @{}
foreach ($reward in $orders.SelectNodes('/KnighthoodOrders/KnighthoodOrder/InvestitureRewards/Reward')) {
    if ($reward.item) { $rewardItemIds[$reward.item] = $true }
    if ($reward.secondary_item) { $rewardItemIds[$reward.secondary_item] = $true }
}

$itemIndex = @{}
foreach ($node in $items.SelectNodes('/Items/*')) {
    Assert-Equipment (-not $itemIndex.ContainsKey($node.id)) "Duplicate BKO item '$($node.id)'."
    $itemIndex[$node.id] = $node
    Assert-Equipment ($node.is_merchandise -eq 'false') "Unexpected is_merchandise on '$($node.id)'."
    if (-not $rewardItemIds.ContainsKey($node.id)) {
        Assert-Equipment ($node.value -eq '1') "Non-relic armory item '$($node.id)' must set value='1'."
    }
    if ($node.LocalName -eq 'CraftedItem') {
        $template = $templates.SelectSingleNode("/CraftingTemplates/CraftingTemplate[@id='$($node.crafting_template)']")
        Assert-Equipment ($null -ne $template) "Unknown template '$($node.crafting_template)' on '$($node.id)'."
        if ($null -eq $template) { continue }
        $recipe = @($node.SelectNodes('Pieces/Piece'))
        foreach ($used in $recipe) {
            Assert-Equipment ($pieceIndex.ContainsKey($used.id)) "Unknown piece '$($used.id)' on '$($node.id)'."
            $allowed = $null -ne $template.SelectSingleNode("UsablePieces/UsablePiece[@piece_id='$($used.id)']")
            if ($pieceIndex.ContainsKey($used.id)) {
                $piece = $pieceIndex[$used.id]
                $allowed = $allowed -or ($null -ne $piece.SelectSingleNode("CraftingTemplates/CraftingTemplate[@id='$($template.id)']"))
                Assert-Equipment ($piece.piece_type -eq $used.Type) "Piece type mismatch '$($used.id)' on '$($node.id)'."
            }
            Assert-Equipment $allowed "Piece '$($used.id)' rejected by template '$($template.id)' for '$($node.id)'."
        }
        $validUsages = 0
        foreach ($usage in $template.SelectNodes('WeaponDescriptions/WeaponDescription')) {
            $description = $transformed.SelectSingleNode("/WeaponDescriptions/WeaponDescription[@id='$($usage.id)']")
            if ($null -eq $description) { continue }
            $acceptsRecipe = $true
            foreach ($used in $recipe) {
                if ($null -eq $description.SelectSingleNode("AvailablePieces/AvailablePiece[@id='$($used.id)']")) { $acceptsRecipe = $false }
            }
            if ($acceptsRecipe) { $validUsages++ }
        }
        Assert-Equipment ($validUsages -gt 0) "No weapon description accepts the recipe for '$($node.id)'; native generation would have no valid weapon statistics."
        if ($template.id -eq 'Javelin') {
            Assert-Equipment ($validUsages -eq 2) "Javelin '$($node.id)' must support both throwing and melee."
        }
    } elseif ($node.Type -in @('Bow', 'Crossbow', 'Arrows', 'Bolts')) {
        $weapon = $node.SelectSingleNode('ItemComponent/Weapon')
        Assert-Equipment ($null -ne $weapon -and [int]$weapon.thrust_damage -gt 0) "Item '$($node.id)' has no positive ranged/ammunition damage."
        if ($node.Type -in @('Arrows', 'Bolts')) {
            Assert-Equipment ([int]$weapon.stack_amount -gt 0) "Item '$($node.id)' has no ammunition stack."
        }
    } elseif ($node.Type -in @('BodyArmor', 'HeadArmor')) {
        $armor = $node.SelectSingleNode('ItemComponent/Armor')
        $protection = if ($node.Type -eq 'BodyArmor') { [int]$armor.body_armor } else { [int]$armor.head_armor }
        Assert-Equipment ($null -ne $armor -and $protection -gt 0) "Item '$($node.id)' has no armor protection."
    }
}

# Resolve native references by ID only: partial DLC overrides need not repeat components.
$knownItems = @{}
foreach ($name in @('SandBoxCore', 'NavalDLC')) {
    $nativeItemDirectory = Join-Path $GameDirectory "Modules/$name/ModuleData"
    $nativeItemFiles = @()
    if ($name -eq 'SandBoxCore') {
        $nativeItemFiles = @(Get-ChildItem -LiteralPath (Join-Path $nativeItemDirectory 'items') -Filter '*.xml' -File)
    } elseif (Test-Path -LiteralPath $nativeItemDirectory) {
        $nativeItemFiles = @(Get-ChildItem -LiteralPath $nativeItemDirectory -Filter '*.xml' -File)
    }
    foreach ($file in $nativeItemFiles) {
        $document = Read-EquipmentXml $file.FullName
        foreach ($node in $document.SelectNodes('/Items/*[@id]')) { $knownItems[$node.id] = $true }
    }
}
foreach ($id in $itemIndex.Keys) { $knownItems[$id] = $true }

$validRelicAttributes = @('Vigor', 'Control', 'Endurance', 'Cunning', 'Social', 'Intelligence')
$checkedTroops = 0
foreach ($order in $orders.SelectNodes('/KnighthoodOrders/KnighthoodOrder')) {
    foreach ($offer in $order.SelectNodes('Armory/Item')) {
        Assert-Equipment ($itemIndex.ContainsKey($offer.id)) "Distributed armory '$($order.id)' references non-exclusive/absent '$($offer.id)'."
    }
    $orderRewards = @{}
    foreach ($reward in $order.SelectNodes('InvestitureRewards/Reward')) {
        $rank = [int]$reward.rank
        Assert-Equipment ($rank -ge 3 -and $rank -le 5) "Investiture reward in '$($order.id)' has invalid rank '$($reward.rank)'."
        Assert-Equipment ($itemIndex.ContainsKey($reward.item)) "Investiture reward '$($reward.item)' in '$($order.id)' is missing from bko_items.xml."
        $orderRewards[$reward.item] = $true
        if ($reward.secondary_item) {
            Assert-Equipment ($itemIndex.ContainsKey($reward.secondary_item)) "Secondary investiture reward '$($reward.secondary_item)' in '$($order.id)' is missing from bko_items.xml."
            $orderRewards[$reward.secondary_item] = $true
        }
        if ($rank -eq 5) {
            Assert-Equipment ($reward.attribute -in $validRelicAttributes) "Rank 5 relic '$($reward.item)' in '$($order.id)' has invalid attribute '$($reward.attribute)'."
        }
    }
    $definitions = @($order.SelectNodes('Troops/Troop')) + @($order)
    foreach ($definition in $definitions) {
        $isPreceptor = $definition.LocalName -eq 'KnighthoodOrder'
        $troopId = if ($isPreceptor) { $definition.preceptor_id } else { $definition.id }
        $troop = $troops.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='$troopId']")
        Assert-Equipment ($null -ne $troop) "Missing troop '$troopId'."
        if ($null -eq $troop) { continue }
        $checkedTroops++
        $sets = @($troop.SelectNodes('Equipments/EquipmentRoster'))
        Assert-Equipment ($sets.Count -eq 1) "Troop '$troopId' must have exactly one equipment set."
        foreach ($set in $sets) {
            foreach ($slot in $set.SelectNodes('equipment')) {
                $id = $slot.id -replace '^Item\.', ''
                Assert-Equipment ($knownItems.ContainsKey($id)) "Unknown equipment '$id' on '$troopId'."
                if ($slot.slot -notin @('Horse','HorseHarness')) {
                    Assert-Equipment ($itemIndex.ContainsKey($id)) "Personal slot '$($slot.slot)' on '$troopId' is not BKO equipment."
                    $inArmory = $null -ne $order.SelectSingleNode("Armory/Item[@id='$id']")
                    if ($isPreceptor) {
                        Assert-Equipment ($inArmory -or $orderRewards.ContainsKey($id)) "Preceptor item '$id' on '$troopId' is neither in Armory nor in InvestitureRewards of '$($order.id)'."
                    } else {
                        Assert-Equipment $inArmory "Personal item '$id' on '$troopId' is not offered in Armory of '$($order.id)'."
                    }
                }
            }
            Assert-Equipment (@($set.SelectNodes('equipment') | Group-Object slot | Where-Object Count -gt 1).Count -eq 0) "Duplicate equipment slot on '$troopId'."
        }
        if ($sets.Count -gt 0) {
            $set = $sets[0]
            $key = $order.id -replace '^order_', ''
            if ($isPreceptor) {
                foreach ($armor in @(@('Body', 'armor'), @('Head', 'helmet'))) {
                    $expected = "Item.bko_${key}_$($armor[1])"
                    Assert-Equipment ($null -ne $set.SelectSingleNode("equipment[@slot='$($armor[0])' and @id='$expected']")) "Preceptor '$troopId' is missing relic '$expected'."
                }
                foreach ($rewardId in $orderRewards.Keys) {
                    Assert-Equipment ($null -ne $set.SelectSingleNode("equipment[@id='Item.$rewardId']")) "Preceptor '$troopId' does not equip investiture reward '$rewardId'."
                }
            } elseif ($troopId -match '_knight$') {
                foreach ($slotName in @('Body', 'Head')) {
                    Assert-Equipment ($null -ne $set.SelectSingleNode("equipment[@slot='$slotName']")) "Knight '$troopId' is missing '$slotName' armor."
                }
                $namedWeapon = @($set.SelectNodes('equipment[starts-with(@slot,"Item")]') | Where-Object {
                    $id = $_.id -replace '^Item\.', ''
                    $itemIndex.ContainsKey($id) -and ($itemIndex[$id].LocalName -eq 'CraftedItem' -or $null -ne $itemIndex[$id].SelectSingleNode('ItemComponent/Weapon'))
                })
                Assert-Equipment ($namedWeapon.Count -gt 0) "Knight '$troopId' has no exclusive weapon."
            }
        }
    }
}
foreach ($case in @(@('wild_hunt_preceptor', 'bko_wild_hunt_arrows', 2), @('dune_wind_preceptor', 'bko_dune_wind_javelins', 2), @('iron_rose_preceptor', 'bko_iron_rose_bolts', 1), @('desert_scorpion_preceptor', 'bko_desert_scorpion_arrows', 1), @('gilded_lance_preceptor', 'bko_gilded_lance_heavy_javelins', 1))) {
    $count = $troops.SelectNodes("/NPCCharacters/NPCCharacter[@id='$($case[0])']/Equipments/EquipmentRoster/equipment[@id='Item.$($case[1])']").Count
    Assert-Equipment ($count -eq $case[2]) "Unexpected ammunition slots on '$($case[0])': $count."
}

if ($failures.Count -gt 0) { throw ($failures -join [Environment]::NewLine) }
Write-Output "PASS: $($itemIndex.Count) BKO items, $checkedTroops single-set troops, valid crafted recipes, ammunition slots and additive/idempotent description transform."
Write-Output 'Static content validation only; run bko.validate_equipment after restarting the game to inspect loaded statistics.'
