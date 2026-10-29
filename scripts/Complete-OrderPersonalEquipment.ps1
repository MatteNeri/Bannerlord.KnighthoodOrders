param([string]$GameDirectory = $env:BANNERLORD_GAME_DIR)
# Content migration: only native references are replaced; existing BKO IDs and all
# horse/harness slots are preserved. Re-running does not boost an item twice.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$data = Join-Path $root 'Bannerlord.KnighthoodOrders/_Module/ModuleData'
$native = @{}
$piecesIndex = @{}
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $GameDirectory 'Modules/SandBoxCore/ModuleData/items') -Filter '*.xml' -File) {
    [xml]$doc = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($node in $doc.SelectNodes('/Items/*[@id]')) { $native[$node.id] = $node }
}
# Resolve DLC-only equipment where present, without overriding full native records with partial definitions.
$dlc = Join-Path $GameDirectory 'Modules/NavalDLC/ModuleData'
if (Test-Path -LiteralPath $dlc) {
    foreach ($file in Get-ChildItem -LiteralPath $dlc -Filter '*.xml' -File) {
        [xml]$doc = Get-Content -LiteralPath $file.FullName -Raw
        foreach ($node in $doc.SelectNodes('/Items/*[@id]')) { if (-not $native.ContainsKey($node.id)) { $native[$node.id] = $node } }
    }
}
[xml]$nativePieces = Get-Content -LiteralPath (Join-Path $GameDirectory 'Modules/Native/ModuleData/crafting_pieces.xml') -Raw
[xml]$nativeDescriptions = Get-Content -LiteralPath (Join-Path $GameDirectory 'Modules/Native/ModuleData/weapon_descriptions.xml') -Raw
foreach ($piece in $nativePieces.CraftingPieces.CraftingPiece) { $piecesIndex[$piece.id] = $piece }
[xml]$items = Get-Content -LiteralPath (Join-Path $data 'bko_items.xml') -Raw
[xml]$pieces = Get-Content -LiteralPath (Join-Path $data 'bko_crafting_pieces.xml') -Raw
[xml]$troops = Get-Content -LiteralPath (Join-Path $data 'spnpccharacters.xml') -Raw
[xml]$orders = Get-Content -LiteralPath (Join-Path $data 'knighthood_orders.xml') -Raw
[xml]$xslt = Get-Content -LiteralPath (Join-Path $data 'bko_weapon_descriptions.xslt') -Raw
$ns = [Xml.XmlNamespaceManager]::new($xslt.NameTable)
$ns.AddNamespace('xsl','http://www.w3.org/1999/XSL/Transform')
$generated = [Collections.Generic.List[object]]::new()
$matrix = [Collections.Generic.List[object]]::new()
$cultureInfo = [Globalization.CultureInfo]::InvariantCulture

function Add-PieceMembership([string]$SourceId, [string]$NewId) {
    # A separate, higher-priority template per description combines all additions;
    # it preserves the original nodes and extends only the exact native membership.
    foreach ($description in $nativeDescriptions.SelectNodes("/WeaponDescriptions/WeaponDescription[AvailablePieces/AvailablePiece[@id='$SourceId'] ]")) {
        $match = "WeaponDescriptions/WeaponDescription[@id='$($description.id)']/AvailablePieces"
        $template = @($xslt.SelectNodes('//xsl:template', $ns) | Where-Object { $_.GetAttribute('match') -eq $match }) | Select-Object -First 1
        if ($null -eq $template) {
            $template = $xslt.CreateElement('xsl','template',$ns.LookupNamespace('xsl')); $template.SetAttribute('match',$match); $template.SetAttribute('priority','2')
            $copy = $xslt.CreateElement('xsl','copy',$ns.LookupNamespace('xsl'))
            $apply = $xslt.CreateElement('xsl','apply-templates',$ns.LookupNamespace('xsl')); $apply.SetAttribute('select','@*|node()')
            [void]$copy.AppendChild($apply); [void]$template.AppendChild($copy); [void]$xslt.DocumentElement.AppendChild($template)
            # Preserve the existing two BKO javelin memberships when this exact rule wins.
            if ($description.id -in @('Javelin','OneHandedPolearm_JavelinAlternative')) {
                foreach ($id in @('bko_dune_wind_javelin_blade','bko_golden_guard_javelin_blade')) { Add-IfPiece $copy $id '' }
            }
        }
        $copy = $template.SelectSingleNode('xsl:copy',$ns)
        Add-IfPiece $copy $NewId $SourceId
    }
}
function Add-IfPiece($Copy,[string]$Id,[string]$SourceId) {
    $condition = $xslt.CreateElement('xsl','if',$ns.LookupNamespace('xsl'))
    $test = "not(AvailablePiece[@id='$Id'])"
    if ($SourceId) { $test = "AvailablePiece[@id='$SourceId'] and $test" }
    $condition.SetAttribute('test',$test)
    $entry = $xslt.CreateElement('AvailablePiece'); $entry.SetAttribute('id',$Id)
    [void]$condition.AppendChild($entry); [void]$Copy.AppendChild($condition)
}

foreach ($order in $orders.SelectNodes('/KnighthoodOrders/KnighthoodOrder')) {
    $key = $order.id -replace '^order_',''
    $name = $order.name -replace '^\{=[^}]+\}','' -replace '^Order of the ',''
    $definitions = @($order.SelectNodes('Troops/Troop'))
    for ($i=0; $i -lt $definitions.Count; $i++) {
        $t = $definitions[$i]; $knight = $i -eq 1
        $attrs = @{recruit_package_size=$(if($knight){1}else{2}); recruit_min_rank=$(if($knight){4}else{2}); recruit_min_chapter_tier=$(if($knight){2}else{1}); recruit_favor_cost=$(if($knight){35}else{25}); recruit_gold_cost=$(if($knight){1500}else{1000}); recruit_gold_cost_rank4=$(if($knight){1275}else{850})}
        foreach($attr in $attrs.Keys) { if(-not $t.HasAttribute($attr)) { $t.SetAttribute($attr,[string]$attrs[$attr]) } }
    }
    foreach ($id in @($definitions.id) + @($order.preceptor_id)) {
        $troop = $troops.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='$id']")
        $squire = $id -match '_bulwark$'; $grade = if($squire){'squire'}else{'knight'}
        foreach ($slot in $troop.SelectNodes('Equipments/EquipmentRoster/equipment')) {
            $sourceId = $slot.id -replace '^Item\.',''
            if ($slot.slot -in @('Horse','HorseHarness') -or $sourceId.StartsWith('bko_')) { continue }
            if (-not $native.ContainsKey($sourceId)) { throw "Missing native item $sourceId on $id/$($slot.slot)" }
            $source = $native[$sourceId]
            # BKO item definitions load even without NavalDLC. Use a core throwing
            # axe recipe for the Nordic personal variant; horses are untouched.
            if ($sourceId -eq 'nord_throwing_axe_1_t5') { $source = $native['southern_throwing_axe_1_t4'] }
            $newId = "bko_${key}_${grade}_${sourceId}"
            if ($null -eq $items.SelectSingleNode("/Items/*[@id='$newId']")) {
                $item = $items.ImportNode($source,$true)
                $item.SetAttribute('id',$newId)
                $nativeName = $source.name -replace '^\{=[^}]+\}',''
                $item.SetAttribute('name',"{=${newId}_name}$name $(if($squire){'Veteran'}else{'Knight'}) $nativeName")
                $item.SetAttribute('value','1'); $item.SetAttribute('is_merchandise','false')
                foreach($flag in @('multiplayer_item','not_merchandise')) { if($item.HasAttribute($flag)){$item.RemoveAttribute($flag)} }
                $armor = $item.SelectSingleNode('ItemComponent/Armor')
                if($null -ne $armor) {
                    foreach($stat in @('head_armor','body_armor','arm_armor','leg_armor')) {
                        if([int]$armor.GetAttribute($stat) -gt 0) { $armor.SetAttribute($stat,[string]([int]$armor.GetAttribute($stat)+$(if($squire){3}else{5}))) }
                    }
                }
                if ($item.LocalName -eq 'CraftedItem') {
                    foreach($part in $item.SelectNodes("Pieces/Piece[@Type='Blade']")) {
                        $basePiece = $piecesIndex[$part.id]
                        if($null -eq $basePiece){throw "Missing blade $($part.id)"}
                        $pieceId = if($sourceId -eq 'nord_throwing_axe_1_t5'){'bko_knight_nord_throwing_blade'}else{"bko_${grade}_$($part.id)"}
                        if($null -eq $pieces.SelectSingleNode("/CraftingPieces/CraftingPiece[@id='$pieceId']")) {
                            $piece = $pieces.ImportNode($basePiece,$true); $piece.SetAttribute('id',$pieceId); $piece.SetAttribute('is_hidden','true')
                            $piece.SetAttribute('name',"{=${pieceId}_name}Order $(if($squire){'Veteran'}else{'Knight'}) Blade")
                            foreach($damage in $piece.SelectNodes('BladeData/Thrust | BladeData/Swing')) {
                                $factor=[double]::Parse($damage.damage_factor,$cultureInfo)
                                $damage.SetAttribute('damage_factor',($factor+$(if($squire){0.10}else{0.16})).ToString('0.####',$cultureInfo))
                            }
                            if($sourceId -eq 'nord_throwing_axe_1_t5') {
                                # Nordic template carries five axes, not the core model's three.
                                # Keep its original base damage factor 3.8 plus Knight increment.
                                $piece.SetAttribute('tier','5')
                                $piece.SelectSingleNode('BladeData').SetAttribute('stack_amount','5')
                                $piece.SelectSingleNode('BladeData/Swing').SetAttribute('damage_factor','3.96')
                            }
                            if($null -eq $piece.SelectSingleNode('CraftingTemplates')) {
                                $templates=$pieces.CreateElement('CraftingTemplates')
                                [xml]$craftingTemplates=Get-Content -LiteralPath (Join-Path $GameDirectory 'Modules/Native/ModuleData/crafting_templates.xml') -Raw
                                foreach($template in $craftingTemplates.SelectNodes('/CraftingTemplates/CraftingTemplate')) {
                                    $admitted=$false
                                    foreach($description in $template.SelectNodes('WeaponDescriptions/WeaponDescription')) {
                                        if($null -ne $nativeDescriptions.SelectSingleNode("/WeaponDescriptions/WeaponDescription[@id='$($description.id)']/AvailablePieces/AvailablePiece[@id='$($part.id)']")) {$admitted=$true}
                                    }
                                    if($admitted) { $n=$pieces.CreateElement('CraftingTemplate');$n.SetAttribute('id',$template.id);[void]$templates.AppendChild($n) }
                                }
                                [void]$piece.AppendChild($templates)
                            }
                            [void]$pieces.DocumentElement.AppendChild($piece)
                            Add-PieceMembership $part.id $pieceId
                        }
                        $part.SetAttribute('id',$pieceId)
                    }
                } else {
                    foreach($weapon in $item.SelectNodes('ItemComponent/Weapon')) {
                        if($item.Type -eq 'Shield') {
                            $weapon.SetAttribute('hit_points',[string]([int]([int]$weapon.hit_points*$(if($squire){1.15}else{1.25}))))
                            $weapon.SetAttribute('body_armor',[string]([int]$weapon.body_armor+$(if($squire){3}else{5})))
                        } else {
                            foreach($stat in @('swing_damage','thrust_damage')) {
                                if([int]$weapon.GetAttribute($stat) -gt 0) {
                                    $bonus = if($item.Type -in @('Arrows','Bolts')){1}elseif($item.Type -in @('Bow','Crossbow')){if($squire){1}else{2}}elseif($item.Type -eq 'Thrown'){if($squire){10}else{16}}else{if($squire){8}else{12}}
                                    $weapon.SetAttribute($stat,[string]([int]$weapon.GetAttribute($stat)+$bonus))
                                }
                            }
                        }
                    }
                }
                [void]$items.DocumentElement.AppendChild($item)
                $generated.Add([pscustomobject]@{ItemId=$newId;NativeId=$sourceId;TemplateId=$source.id;Grade=$grade})
            }
            $slot.SetAttribute('id',"Item.$newId")
            if($null -eq $order.SelectSingleNode("Armory/Item[@id='$newId']")) {
                $offer=$orders.CreateElement('Item'); $offer.SetAttribute('id',$newId)
                $rank=5;$favor=60;$gold=10000;$category='weapon'
                if($squire){$favor=40;$gold=6500}
                switch($source.Type) {
                    {$_ -in @('Arrows','Bolts')} {$rank=3;$favor=15;$gold=1500;$category='ammunition'}
                    'Shield' {$favor=40;$gold=6500;$category='shield';if($squire){$favor=30;$gold=5000}}
                    'BodyArmor' {$rank=7;$favor=75;$gold=18000;$category='armor';if($squire){$favor=60;$gold=14000}}
                    'HeadArmor' {$rank=6;$favor=45;$gold=7000;$category='armor';if($squire){$favor=35;$gold=5500}}
                    {$_ -in @('LegArmor','HandArmor','Cape')} {$rank=6;$favor=30;$gold=4500;$category='armor';if($squire){$favor=25;$gold=3500}}
                }
                foreach($pair in @(@('min_rank',$rank),@('favor_cost',$favor),@('gold_cost',$gold),@('category',$category))) {$offer.SetAttribute($pair[0],[string]$pair[1])}
                [void]$order.SelectSingleNode('Armory').AppendChild($offer)
            }
        }
        foreach($slot in $troop.SelectNodes('Equipments/EquipmentRoster/equipment')) {
            $matrix.Add([pscustomobject]@{Order=$order.id;Troop=$id;Slot=$slot.slot;Item=($slot.id -replace '^Item\.','');Scope=$(if($slot.slot -in @('Horse','HorseHarness')){'preserved'}else{'personal'})})
        }
    }
}
$items.Save((Join-Path $data 'bko_items.xml'));$pieces.Save((Join-Path $data 'bko_crafting_pieces.xml'))
$orders.Save((Join-Path $data 'knighthood_orders.xml'));$troops.Save((Join-Path $data 'spnpccharacters.xml'));$xslt.Save((Join-Path $data 'bko_weapon_descriptions.xslt'))
$matrix | Export-Csv -LiteralPath (Join-Path $root 'docs/ORDER_PERSONAL_EQUIPMENT_MATRIX.csv') -NoTypeInformation -Encoding utf8
if($generated.Count -gt 0){$generated | Export-Csv -LiteralPath (Join-Path $root 'docs/ORDER_PERSONAL_EQUIPMENT_SOURCES.csv') -NoTypeInformation -Encoding utf8}
Write-Output "Generated $($generated.Count) personal items; $($matrix.Count) audited slots. Horse/harness references are unchanged."
