param([string]$ResultPath)

$ErrorActionPreference='Stop'
$repositoryRoot=Split-Path $PSScriptRoot -Parent
if (-not $ResultPath) { $ResultPath=Join-Path $repositoryRoot 'artifacts/offline-tests/2026-10-15/content-audit.json' }
$data=Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/_Module/ModuleData'
$ordersXml=[xml](Get-Content -LiteralPath (Join-Path $data 'knighthood_orders.xml') -Raw)
$troopsXml=[xml](Get-Content -LiteralPath (Join-Path $data 'spnpccharacters.xml') -Raw)
$itemsXml=[xml](Get-Content -LiteralPath (Join-Path $data 'bko_items.xml') -Raw)
$plan=Get-Content -LiteralPath (Join-Path $repositoryRoot 'docs/ORDER_ROSTER_EQUIPMENT_IMPLEMENTATION_PLAN.md') -Raw
$orders=@($ordersXml.SelectNodes('/KnighthoodOrders/KnighthoodOrder'))
$results=[Collections.Generic.List[object]]::new()

function Add-Audit([string]$Id,[bool]$Passed,[string]$Description,$Observed,[bool]$Design=$false) {
    $status=if($Passed){'PASS'}elseif($Design){'DESIGN-GAP'}else{'FAIL'}
    $results.Add([pscustomobject]@{Id=$Id;Status=$status;Description=$Description;Observed=$Observed})
    Write-Output "$status $Id - $Description"
}

$cultures=@($orders | Group-Object culture)
Add-Audit 'CAT-14' ($orders.Count -eq 14 -and $cultures.Count -eq 7 -and @($cultures | Where-Object Count -ne 2).Count -eq 0) 'Distributed catalog: two orders per culture' @($cultures | Select-Object Name,Count)
$withoutNaval=@($orders | Where-Object { $_.GetAttribute('required_module') -ne 'NavalDLC' })
Add-Audit 'CAT-OPTIONAL' ($withoutNaval.Count -eq 12) 'Static optional-module filtering leaves twelve orders without NavalDLC' $withoutNaval.Count
Add-Audit 'CAT-IDS' (@($orders | Group-Object id | Where-Object Count -gt 1).Count -eq 0) 'Order IDs are unique' @($orders.id)
Add-Audit 'CAT-EBON' ($null -eq $ordersXml.SelectSingleNode("//*[@id='order_ebon_falcon' or @order_id='order_ebon_falcon']")) 'Removed Ebon Falcon has no obsolete catalog references' $null
$golden=$ordersXml.SelectSingleNode("/KnighthoodOrders/KnighthoodOrder[@id='order_gilded_lance']")
Add-Audit 'CAT-GOLDEN' ($golden.GetAttribute('name') -match 'Golden Guard') 'Golden Guard keeps its stable order ID' $golden.GetAttribute('name')

$broken=@()
foreach($order in $orders) {
    foreach($definition in $order.SelectNodes('Troops/Troop')) {
        if($null -eq $troopsXml.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='$($definition.id)']")) { $broken+=$definition.id }
    }
    if($null -eq $troopsXml.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='$($order.preceptor_id)']")) { $broken+=$order.preceptor_id }
}
Add-Audit 'REF-TROOPS' ($broken.Count -eq 0) 'All troop and Preceptor references exist' $broken
$brokenRivals=@()
foreach($rival in $ordersXml.SelectNodes('//RivalOrders/Rival')) {
    $id=if($rival.HasAttribute('id')){$rival.GetAttribute('id')}else{$rival.GetAttribute('order_id')}
    if($null -eq $ordersXml.SelectSingleNode("/KnighthoodOrders/KnighthoodOrder[@id='$id']")) { $brokenRivals+=$id }
}
Add-Audit 'REF-RIVALS' ($brokenRivals.Count -eq 0) 'Distributed rival references resolve' $brokenRivals
$duplicates=@($troopsXml.SelectNodes('/NPCCharacters/NPCCharacter') | Group-Object id | Where-Object Count -gt 1)
Add-Audit 'REF-NPC-IDS' ($duplicates.Count -eq 0) 'NPC IDs are unique' @($duplicates.Name)

$ranks=@($ordersXml.SelectNodes('/KnighthoodOrders/Progression/Rank'))
$caps=@{}
foreach($rank in $ranks){$caps[[int]$rank.level]=[int]$rank.favor_cap}
$offers=@($ordersXml.SelectNodes('//Armory/Item'))
$badOffers=@($offers | Where-Object { [int]$_.min_rank -notin 1..10 -or [int]$_.favor_cost -lt 0 -or [int]$_.gold_cost -lt 0 -or [int]$_.favor_cost -gt $caps[[int]$_.min_rank] })
Add-Audit 'ARM-AFFORDABLE' ($badOffers.Count -eq 0) 'All offers fit the favor cap of their unlock rank' @($badOffers.id)
$duplicateOffers=@()
foreach($order in $orders){$duplicateOffers+=@($order.SelectNodes('Armory/Item') | Group-Object id | Where-Object Count -gt 1 | ForEach-Object { $order.id+':'+$_.Name })}
Add-Audit 'ARM-UNIQUE' ($duplicateOffers.Count -eq 0) 'Distributed armories contain no duplicate option IDs' $duplicateOffers
$unoffered=@($itemsXml.SelectNodes('/Items/*') | Where-Object { $_.id -notin $offers.id } | ForEach-Object {$_.id})
Add-Audit 'ARM-COVERAGE' ($unoffered.Count -eq 0) 'Every exclusive item is offered by an armory' $unoffered
$missingMembership=@($orders | Where-Object {$null -eq $_.SelectSingleNode('MembershipRequirements')} | ForEach-Object {$_.id})
Add-Audit 'DESIGN-MEMBERSHIP-XML' ($missingMembership.Count -eq 0) 'Per-order membership requirements are explicit in distributed XML' $missingMembership $true
$nonNeutral=@($orders | Where-Object {[int]$_.FoundingRequirements.min_relation -ne 0} | ForEach-Object {[pscustomobject]@{Order=$_.id;Relation=[int]$_.FoundingRequirements.min_relation}})
Add-Audit 'DESIGN-FOUNDING-RELATION' ($nonNeutral.Count -eq 0) 'Chapter founding accepts neutral relation as agreed' $nonNeutral $true

$names=@{}
foreach($order in $orders){$name=$order.GetAttribute('name') -replace '^\{=[^}]+\}','' -replace '^Order of the ',''; $names[$name]=$order}
$skillFailures=@()
$rows=[regex]::Matches($plan,'(?m)^\| ([^|]+) \| ([^|]+) \| (\d+) / (\d+) \| ([^|]+) \| (\d+) / (\d+) \|\s*$')
$checkedSkills=0
foreach($row in $rows) {
    $name=$row.Groups[1].Value.Trim()
    if(-not $names.ContainsKey($name)){continue}
    $order=$names[$name]
    foreach($role in @(@('bulwark',2,3,4,100),@('knight',5,6,7,150))) {
        $id=($order.id -replace '^order_','')+'_'+$role[0]
        $troop=$troopsXml.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='$id']")
        $expected=@{OneHanded=$role[4];TwoHanded=$role[4];Polearm=$role[4];Bow=$role[4];Crossbow=$role[4];Throwing=$role[4];Athletics=[int]$row.Groups[$role[2]].Value;Riding=[int]$row.Groups[$role[3]].Value}
        foreach($entry in [regex]::Matches($row.Groups[$role[1]].Value,'(\w+) (\d+)')){$expected[$entry.Groups[1].Value]=[int]$entry.Groups[2].Value}
        foreach($skill in $expected.Keys){$node=$troop.SelectSingleNode("skills/skill[@id='$skill']"); if($null -eq $node -or [int]$node.value -ne $expected[$skill]){$skillFailures+="$id $skill expected=$($expected[$skill]) observed=$($node.value)"};$checkedSkills++}
    }
}
Add-Audit 'SKILLS-MATRIX' ($rows.Count -eq 14 -and $checkedSkills -eq 224 -and $skillFailures.Count -eq 0) 'All 224 weapon/Athletics/Riding values match the approved matrix' $skillFailures
$marinerFailures=@()
foreach($key in @('sea_drake','storm_raven')){foreach($role in @(@('bulwark',100),@('knight',125))){$id=$key+'_'+$role[0];$node=$troopsXml.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='$id']/skills/skill[@id='Mariner']");if($null -eq $node -or [int]$node.value -ne $role[1]){$marinerFailures+=$id}}}
Add-Audit 'SKILLS-MARINER' ($marinerFailures.Count -eq 0) 'Both Nordic troop pairs have approved Mariner values' $marinerFailures
$navalTroops=@('sea_drake_bulwark','sea_drake_knight')
$marinerFlagFailures=@()
foreach($troop in $troopsXml.SelectNodes('/NPCCharacters/NPCCharacter')){$hasTrait=$null -ne $troop.SelectSingleNode("Traits/Trait[@id='NavalSoldier' and @value='1']");$expected=$troop.GetAttribute('id') -in $navalTroops;if($hasTrait -ne $expected){$marinerFlagFailures+=[pscustomobject]@{Troop=$troop.GetAttribute('id');ExpectedMariner=$expected;HasNavalSoldierTrait=$hasTrait}}}
Add-Audit 'TROOPS-MARINER-FLAG' ($marinerFlagFailures.Count -eq 0) 'Only the two Sea Drake soldiers carry the NavalSoldier trait that drives IsMariner' $marinerFlagFailures

$mountedSquires=@('verdant_oak','wild_hunt','frost_boar','crimson_horde','storm_raven')
$mountedKnights=@('steel_lily','iron_rose','frost_boar','solar_eagle','desert_scorpion','dune_wind','steppe_drake','crimson_horde','storm_raven')
$mountFailures=@()
foreach($order in $orders){$key=$order.id -replace '^order_','';foreach($role in @('bulwark','knight')){$id=$key+'_'+$role;$expected=if($role -eq 'bulwark'){$key -in $mountedSquires}else{$key -in $mountedKnights};$hasHorse=$null -ne $troopsXml.SelectSingleNode("/NPCCharacters/NPCCharacter[@id='$id']/Equipments/EquipmentRoster/equipment[@slot='Horse']");if($expected -ne $hasHorse){$mountFailures+=[pscustomobject]@{Troop=$id;ExpectedMounted=$expected;HorsePresent=$hasHorse}}}}
Add-Audit 'DESIGN-MOUNTED-ROLES' ($mountFailures.Count -eq 0) 'Foot/mounted roles match the approved design' $mountFailures $true
$banners=@($orders | ForEach-Object {$_.Banner.code})
Add-Audit 'BANNERS-UNIQUE' (@($banners | Group-Object | Where-Object Count -gt 1).Count -eq 0) 'Distributed banner codes are distinct' $banners.Count
$nativeBanners=[xml](Get-Content -LiteralPath (Join-Path $env:BANNERLORD_GAME_DIR 'Modules/Native/ModuleData/banner_icons.xml') -Raw)
$bannerFailures=@()
foreach($order in $orders){$values=$order.Banner.code.Split('.');for($offset=0;$offset -lt $values.Count;$offset+=10){foreach($color in @($values[$offset+1],$values[$offset+2])){if($null -eq $nativeBanners.SelectSingleNode("//BannerColors/Color[@id='$color']")){$bannerFailures+="$($order.id): color $color"}};$icon=$values[$offset];$reference=if($offset -eq 0){$nativeBanners.SelectSingleNode("//BannerIconGroup/Background[@id='$icon']")}else{$nativeBanners.SelectSingleNode("//BannerIconGroup/*[not(self::Background) and @id='$icon']")};if($null -eq $reference){$bannerFailures+="$($order.id): icon/background $icon"}}}
Add-Audit 'BANNERS-NATIVE-IDS' ($bannerFailures.Count -eq 0) 'Banner backgrounds/icons/colors exist in installed Native XML (not a rendering test)' $bannerFailures

$behaviorSource=Get-Content -LiteralPath (Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/Behaviors/KnighthoodOrderCampaignBehavior.cs') -Raw
$syncKeys=@([regex]::Matches($behaviorSource,'dataStore\.SyncData\("([^"]+)"') | ForEach-Object {$_.Groups[1].Value})
$duplicateKeys=@($syncKeys | Group-Object | Where-Object Count -gt 1 | ForEach-Object {$_.Name})
Add-Audit 'SAVE-SYNC-KEYS' ($duplicateKeys.Count -eq 0) 'Campaign SyncData keys are unique (metadata only)' $duplicateKeys
$saveDefiner=Get-Content -LiteralPath (Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/Core/Data/KnighthoodOrderSaveDefiner.cs') -Raw
$typeIds=@([regex]::Matches($saveDefiner,'Add(?:Class|Enum)Definition\(typeof\([^)]*\),\s*(\d+)\)') | ForEach-Object {$_.Groups[1].Value})
Add-Audit 'SAVE-TYPE-IDS' (@($typeIds | Group-Object | Where-Object Count -gt 1).Count -eq 0) 'Local save class/enum IDs are unique (not a serialization test)' $typeIds
$attributeDuplicates=@()
foreach($file in @(Get-ChildItem -LiteralPath (Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/Core/Data') -Filter '*.cs' -File)+(Get-Item -LiteralPath (Join-Path $repositoryRoot 'Bannerlord.KnighthoodOrders/Quests/KnighthoodOrderQuest.cs'))){$body=Get-Content -LiteralPath $file.FullName -Raw;$attributeIds=@([regex]::Matches($body,'\[Saveable(?:Field|Property)\((\d+)\)\]') | ForEach-Object {$_.Groups[1].Value});$attributeDuplicates+=@($attributeIds | Group-Object | Where-Object Count -gt 1 | ForEach-Object {$file.Name+':'+$_.Name})}
Add-Audit 'SAVE-MEMBER-IDS' ($attributeDuplicates.Count -eq 0) 'Persisted data/quest member IDs are unique in the inspected single-class files' $attributeDuplicates

$baseBodies=@{steel_lily='coat_of_plates_over_mail';iron_rose='coat_of_plates_over_mail';verdant_oak='battania_noble_armor';wild_hunt='battania_noble_armor';silver_wolf='sturgian_lamellar_fortified';frost_boar='northern_brass_lamellar_over_mail';solar_eagle='imperial_scale_armor';gilded_lance='imperial_scale_armor';desert_scorpion='aserai_full_scale_armor_on_chain';dune_wind='aserai_full_scale_armor_on_chain';steppe_drake='khuzait_heavy_armor';crimson_horde='khuzait_heavy_armor';sea_drake='sturgian_lamellar_fortified';storm_raven='sturgian_lamellar_fortified'}
$nativeBodies=[xml](Get-Content -LiteralPath (Join-Path $env:BANNERLORD_GAME_DIR 'Modules/SandBoxCore/ModuleData/items/body_armors.xml') -Raw)
$armorFailures=@()
foreach($key in $baseBodies.Keys){$basis=$nativeBodies.SelectSingleNode("/Items/Item[@id='$($baseBodies[$key])']");$item=$itemsXml.SelectSingleNode("/Items/Item[@id='bko_${key}_armor']");if($null -eq $basis -or $null -eq $item){$armorFailures+=$key;continue};foreach($zone in @(@('body_armor',8),@('leg_armor',3),@('arm_armor',3))){$original=[int]$basis.ItemComponent.Armor.GetAttribute($zone[0]);$expected=$original+$(if($original -gt 0){$zone[1]}else{0});$observed=[int]$item.ItemComponent.Armor.GetAttribute($zone[0]);if($expected -ne $observed){$armorFailures+="$key $($zone[0]) expected=$expected observed=$observed"}};if([double]$basis.weight -ne [double]$item.weight -or $basis.mesh -ne $item.mesh){$armorFailures+="$key mesh/weight mismatch"}}
Add-Audit 'ARMOR-BODIES' ($armorFailures.Count -eq 0) 'Fourteen reinforced bodies preserve base meshes/weights and expected protection' $armorFailures

[void](New-Item -ItemType Directory -Path (Split-Path $ResultPath) -Force)
ConvertTo-Json -InputObject @($results.ToArray()) -Depth 6 | Set-Content -LiteralPath $ResultPath -Encoding utf8
if(@($results | Where-Object Status -eq 'FAIL').Count -gt 0){exit 1}
exit 0
