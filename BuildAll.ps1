$ErrorActionPreference = "Stop"

#----------------------------------------------------------------------------
# Update-TagsInText
#
# Use a dictionary of string pairs to replace placeholders in a text string.
#----------------------------------------------------------------------------
function Update-TagsInText{
    param(
        [string]$Text,
        [hashtable]$Tags,
        [string]$Prefix = "#",
        [string]$Suffix = "#"
    )

    foreach ($tag in $Tags.GetEnumerator()) {
        $Text = $Text -replace [regex]::Escape($Prefix + $tag.Key + $Suffix), $tag.Value
    }
    return $Text
}

#----------------------------------------------------------------------------
# Resolve-TemplateConditionals
#
# Evaluate the generation-time #if / #elif / #else / #endif blocks and emit only the branch that
# applies to the type being generated, so a generated file carries its own code and nothing else.
#
# A template declares its symbol with "#define <something>__Name__" on the first line, which is how
# the symbols are recognised: the full set is that line substituted with every Name in the build
# data, and the one that is "defined" is the substitution for the type being generated now.
#
# Anything outside that set is left exactly as it is - NET8_0_OR_GREATER and friends are evaluated
# by the C# compiler per target framework, not here, and must survive into the output.
#----------------------------------------------------------------------------
function Resolve-TemplateConditionals {
    param(
        [string]$Text,
        [string]$DefinedSymbol,
        [string[]]$KnownSymbols
    )

    # Split on newline only, so each line keeps any carriage return and the endings round-trip
    $lines  = $Text -split "`n"
    $output = [System.Collections.Generic.List[string]]::new()
    $frames = [System.Collections.Generic.List[hashtable]]::new()

    foreach ($line in $lines) {
        $bare = $line.TrimEnd("`r")

        # Suppressed while any enclosing generation-time branch is the one not being taken
        $suppressed = $false
        foreach ($frame in $frames) {
            if ($frame.IsOurs -and -not $frame.Emitting) {
                $suppressed = $true
            }
        }

        if ($bare -match '^\s*#define\s+(\S+)\s*$' -and $Matches[1] -eq $DefinedSymbol) {
            continue    # the symbol exists only to drive the conditionals below
        }

        if ($bare -match '^\s*#if\s+(\S+)\s*$') {
            $symbol = $Matches[1]
            if ($KnownSymbols -contains $symbol) {
                $taken = ($symbol -eq $DefinedSymbol)
                $frames.Add(@{ IsOurs = $true; Emitting = $taken; AnyTaken = $taken })
                continue
            }

            $frames.Add(@{ IsOurs = $false; Emitting = $true; AnyTaken = $true })
            if (-not $suppressed) { $output.Add($line) }
            continue
        }

        if ($bare -match '^\s*#elif\s+(\S+)\s*$' -and $frames.Count -gt 0 -and $frames[-1].IsOurs) {
            $symbol = $Matches[1]
            $taken = (-not $frames[-1].AnyTaken) -and ($symbol -eq $DefinedSymbol)
            $frames[-1].Emitting = $taken
            $frames[-1].AnyTaken = $frames[-1].AnyTaken -or $taken
            continue
        }

        if ($bare -match '^\s*#else\s*$' -and $frames.Count -gt 0 -and $frames[-1].IsOurs) {
            $frames[-1].Emitting = -not $frames[-1].AnyTaken
            $frames[-1].AnyTaken = $true
            continue
        }

        if ($bare -match '^\s*#endif\s*$' -and $frames.Count -gt 0) {
            $wasOurs = $frames[-1].IsOurs
            $frames.RemoveAt($frames.Count - 1)
            if ($wasOurs) { continue }
            if (-not $suppressed) { $output.Add($line) }
            continue
        }

        if (-not $suppressed) { $output.Add($line) }
    }

    if ($frames.Count -ne 0) {
        throw [System.InvalidOperationException]::new(
            "Unbalanced conditional directives: $($frames.Count) block(s) left open."
            )
    }

    # Collapse the runs of blank lines that removing a branch leaves behind
    $joined = $output -join "`n"
    return [regex]::Replace($joined, "(?
){3,}", "`$1`$1")
}

#----------------------------------------------------------------------------
# Write-GeneratedFile
#
# Write generated content to disk, and confirm it arrived intact.
#
# This replaces a pair of fixed 100ms Start-Sleep calls that were added to work around generated
# files occasionally being written as zero bytes. The cause was never identified, and a sleep can
# only ever make it less likely - so this verifies the result instead, and fails loudly with the
# path and the byte counts if a write does not land. Retried once, since a transient cause would
# not survive a second attempt.
#----------------------------------------------------------------------------
function Write-GeneratedFile {
    param(
        [string]$Path,
        [string]$Content
    )

    $encoding = [System.Text.UTF8Encoding]::new($false)
    $expected = $encoding.GetByteCount($Content)

    foreach ($attempt in 1..2) {
        [System.IO.File]::WriteAllText($Path, $Content, $encoding)

        $actual = (Get-Item -Path $Path).Length
        if ($actual -eq $expected) {
            return
        }

        Write-Warning "Wrote $actual bytes to $Path, expected $expected - retrying (attempt $attempt)"
    }

    throw [System.IO.IOException]::new(
        "Failed to write $Path correctly: got $((Get-Item -Path $Path).Length) bytes, expected $expected."
        )
}

#----------------------------------------------------------------------------
# Remove-TemplateOnlyBlocks
#
# Strip the "template-only" blocks from generated output.
#
# A template is a valid C# file so that an editor can highlight and resolve it, which means its
# placeholders have to resolve to something while editing. The aliases that arrange that are wrapped
# in a template-only block and removed on the way out - after substitution they would read
# "using int = System.Int32;", which is not valid C#.
#----------------------------------------------------------------------------
function Remove-TemplateOnlyBlocks {
    param(
        [string]$Text
    )

    return [regex]::Replace(
        $Text,
        "(?ms)^[ 	]*//[ 	]*<template-only>.*?//[ 	]*</template-only>[ 	]*?
",
        ""
        )
}

#----------------------------------------------------------------------------
# Write-HostBanner
#
# Write a head banner to the console with a given text.
#----------------------------------------------------------------------------
function Write-HostBanner {
    param(
        [string]$Text
    )

    $length = (($Text.Length + 4), 70 | Measure -Max).Maximum
    $line = "-" * $length

    Write-Host $line      -ForegroundColor Yellow
    Write-Host "-- $Text" -ForegroundColor Yellow
    Write-Host $line      -ForegroundColor Yellow
}

#----------------------------------------------------------------------------

$verbose           = $True
$template_wildcard = "*.Template.cs"
$data_filename     = "BuildData.ps1"

Set-Location -Path $PSScriptRoot

$templates = Get-Childitem -Path $PSScriptRoot -Include $template_wildcard -Recurse
Write-Host "$($templates.Length) templates found"

  if ($verbose -eq $True) {
    Write-HostBanner "Templates"

    $index = 0
    foreach ($template in $templates) {
      ++$index
      Write-Host "${index}: Template: $($template.FullName)"
    }
  }


foreach ($template in $templates) {
  Write-Host
  Write-HostBanner "Processing: $($template.FullName)"

  Push-Location -Path $template.DirectoryName

  if ( -Not (Test-Path -Path $data_filename)) {
    throw [System.IO.FileNotFoundException]::new(
      "Template data file not found beside the template: $($template.FullName)",
      (Join-Path $template.DirectoryName $data_filename)
      )
  }

  # Preset variables to be populated
  $output_filename_template = "";
  $build_data = @{ }
  $Tag_Prefix = "#"
  $Tag_Suffix = "#"

  Write-Host "-- Loading template data from: $data_filename"
  . "./$data_filename"

  # Validate variables were set
  if ($output_filename_template -eq "") {
    throw [System.InvalidOperationException]::new(
      "Build data script set no `$output_filename_template: $(Join-Path $template.DirectoryName $data_filename)"
      )
  }

  if ($build_data.Count -eq 0) {
    throw [System.InvalidOperationException]::new(
      "Build data script defined no entries in `$build_data, so there is nothing to generate: $(Join-Path $template.DirectoryName $data_filename)"
      )
  }

  # Remove previous generated files
  $wildcard = Update-TagsInText -Text $output_filename_template -Tags @{ "Name" = "*" } -Prefix $Tag_Prefix -Suffix $Tag_Suffix
  if ($verbose -eq $True) {
    Write-Host "-- Removing previous generated files matching: $wildcard"
  }
  Remove-Item -Path (Join-Path $template.DirectoryName $wildcard) -ErrorAction SilentlyContinue

  $template_content = (Get-Content -Path $template.FullName -Raw -Encoding UTF8)

  # An empty read here is the one failure that silently produces a directory full of zero byte
  # files: every output for this template is substituted from this string. Get-Content returns
  # $null for an empty file, and the substitution of $null yields "", which writes cleanly.
  if ([string]::IsNullOrWhiteSpace($template_content)) {
    throw [System.IO.IOException]::new(
      "Read no content from template: $($template.FullName). The file is empty, or was unreadable at the moment it was read."
      )
  }

  # The #define on the first line names this template's generation-time symbol. Substituting it with
  # every Name gives the full set, which is what tells a generation-time conditional apart from a
  # compile-time one such as NET8_0_OR_GREATER.
  $defined_symbol_template = $null
  $known_symbols = @()
  if ($template_content -match '(?m)^\s*#define\s+(\S+)\s*$') {
    $defined_symbol_template = $Matches[1]
    $known_symbols = $build_data.GetEnumerator() | ForEach-Object {
      Update-TagsInText -Text $defined_symbol_template -Tags $_.Value -Prefix $Tag_Prefix -Suffix $Tag_Suffix
    }

    if ($verbose -eq $True) {
      Write-Host "-- Resolving conditionals for $($known_symbols.Count) symbols, e.g. $($known_symbols[0])"
    }
  }

  # Iterate each definition
  Write-Host "-- Generating $($build_data.Count) files"
  foreach($definition in $build_data.GetEnumerator())
  {
      $output_filename = Update-TagsInText -Text $output_filename_template -Tags $definition.Value -Prefix $Tag_Prefix -Suffix $Tag_Suffix

    Write-Host "-- Building: $($definition.Key) -> ${output_filename}"
    $output_content = Update-TagsInText -Text $template_content -Tags $definition.Value -Prefix $Tag_Prefix -Suffix $Tag_Suffix
    $output_content = Remove-TemplateOnlyBlocks -Text $output_content

    if ($defined_symbol_template) {
      $defined_symbol = Update-TagsInText -Text $defined_symbol_template -Tags $definition.Value -Prefix $Tag_Prefix -Suffix $Tag_Suffix
      $output_content = Resolve-TemplateConditionals -Text $output_content -DefinedSymbol $defined_symbol -KnownSymbols $known_symbols
    }
    $output_path = Join-Path $template.DirectoryName $output_filename
    Write-GeneratedFile -Path $output_path -Content $output_content
  }

  Pop-Location
}

Write-Host
Write-HostBanner "Finished - $($templates.Length) templates processed"
