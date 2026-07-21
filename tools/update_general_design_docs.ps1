param(
    [string]$PropDoc = "docs\GameDesign\GeneralPropDesign.docx",
    [string]$CardDoc = "docs\GameDesign\GeneralCardDesign.docx"
)

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$wNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main"

function Get-PlainText($node, $ns) {
    $texts = $node.SelectNodes(".//w:t", $ns) | ForEach-Object { $_.'#text' }
    return ($texts -join "")
}

function Set-NodeText($node, $ns, [string]$value) {
    $texts = @($node.SelectNodes(".//w:t", $ns))
    if ($texts.Count -eq 0) {
        return
    }

    $texts[0].'#text' = $value
    for ($i = 1; $i -lt $texts.Count; $i++) {
        $texts[$i].'#text' = ""
    }
}

function AppendParagraph($xml, $body, [string]$text) {
    $p = $xml.CreateElement("w", "p", $wNs)
    $r = $xml.CreateElement("w", "r", $wNs)
    $t = $xml.CreateElement("w", "t", $wNs)
    $t.InnerText = $text
    [void]$r.AppendChild($t)
    [void]$p.AppendChild($r)

    $sectPr = $body.SelectSingleNode("./w:sectPr", (New-NsManager $xml))
    if ($sectPr -ne $null) {
        [void]$body.InsertBefore($p, $sectPr)
    } else {
        [void]$body.AppendChild($p)
    }
}

function New-NsManager($xml) {
    $ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
    $ns.AddNamespace("w", $wNs)
    return $ns
}

function Update-DocxXml([string]$path, [scriptblock]$mutate) {
    $resolved = (Resolve-Path $path).Path
    $zip = [System.IO.Compression.ZipFile]::Open($resolved, [System.IO.Compression.ZipArchiveMode]::Update)
    try {
        $entry = $zip.GetEntry("word/document.xml")
        if ($entry -eq $null) {
            throw "word/document.xml not found in $path"
        }

        $reader = New-Object System.IO.StreamReader($entry.Open(), [System.Text.Encoding]::UTF8)
        $xmlText = $reader.ReadToEnd()
        $reader.Close()

        [xml]$xml = $xmlText
        $ns = New-NsManager $xml
        & $mutate $xml $ns

        $entry.Delete()
        $newEntry = $zip.CreateEntry("word/document.xml")
        $writer = New-Object System.IO.StreamWriter($newEntry.Open(), (New-Object System.Text.UTF8Encoding($false)))
        $xml.Save($writer)
        $writer.Close()
    }
    finally {
        $zip.Dispose()
    }
}

Update-DocxXml $PropDoc {
    param($xml, $ns)

    foreach ($textNode in @($xml.SelectNodes("//w:t", $ns))) {
        $textNode.'#text' = $textNode.'#text'.Replace("道具价格", "道具优惠").Replace("刷新价格", "刷新优惠")
    }

    foreach ($row in @($xml.SelectNodes("//w:tr", $ns))) {
        $cells = @($row.SelectNodes("./w:tc", $ns))
        if ($cells.Count -lt 4) {
            continue
        }

        $name = (Get-PlainText $cells[1] $ns).Trim()
        switch ($name) {
            "亢奋剂" {
                Set-NodeText $cells[3] $ns "蓝"
            }
            "珍珠" {
                Set-NodeText $cells[2] $ns "幸运+4，每永久持有10幸运，伤害加成+1"
            }
            "神像" {
                Set-NodeText $cells[0] $ns "58"
            }
            "红宝石" {
                Set-NodeText $cells[0] $ns "59"
            }
            "十字架" {
                Set-NodeText $cells[0] $ns "60"
            }
            "面具" {
                Set-NodeText $cells[0] $ns "61"
            }
            "珍珠" {
                Set-NodeText $cells[0] $ns "62"
                Set-NodeText $cells[2] $ns "幸运+4，每永久持有10幸运，伤害加成+1"
            }
            "锦鲤" {
                Set-NodeText $cells[0] $ns "63"
            }
            "种子" {
                Set-NodeText $cells[0] $ns "64"
            }
            "卷轴" {
                Set-NodeText $cells[0] $ns "65"
            }
            "沙漏" {
                Set-NodeText $cells[0] $ns "66"
            }
            "甲虫" {
                Set-NodeText $cells[0] $ns "67"
            }
            "骰子" {
                Set-NodeText $cells[0] $ns "68"
            }
            "和平鸽" {
                Set-NodeText $cells[0] $ns "69"
            }
        }
    }
}

Update-DocxXml $CardDoc {
    param($xml, $ns)

    foreach ($row in @($xml.SelectNodes("//w:tr", $ns))) {
        $cells = @($row.SelectNodes("./w:tc", $ns))
        if ($cells.Count -lt 6) {
            continue
        }

        $name = (Get-PlainText $cells[1] $ns).Trim()
        switch ($name) {
            "自救" {
                Set-NodeText $cells[5] $ns "4"
            }
            "自救+" {
                Set-NodeText $cells[5] $ns "#"
            }
            "爆喝" {
                Set-NodeText $cells[5] $ns "6"
            }
            "爆喝+" {
                Set-NodeText $cells[5] $ns "#"
            }
            "王国赞助" {
                Set-NodeText $cells[5] $ns "8"
            }
            "王国赞助+" {
                Set-NodeText $cells[5] $ns "#"
            }
        }
    }

    $body = $xml.SelectSingleNode("//w:body", $ns)
    $note = "注释：通用卡牌包括普通卡和诅咒卡，只会从事件中获得。诅咒卡不能直接在战备阶段删除，只能在事件中移除，或拥有“魔戒”后直接移除；但“虚伪”无论通过事件或“魔戒”都不能被移除。"
    $fullText = Get-PlainText $body $ns
    if (-not $fullText.Contains($note)) {
        AppendParagraph $xml $body $note
    }
}

Write-Output "Updated $PropDoc"
Write-Output "Updated $CardDoc"
