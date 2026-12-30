$Tag_Prefix = "__"
$Tag_Suffix = "__"

$output_filename_template = "Convert__Name__ExtensionsTestsDataSource.generated.cs"

$build_data = @{
    "Bool" = @{ "Name" = "Bool"; "Type" = "bool" }

    "DateTime" = @{ "Name" = "DateTime"; "Type" = "DateTime" }
    "DateTimeOffset" = @{ "Name" = "DateTimeOffset"; "Type" = "DateTimeOffset" }
    "TimeSpan" = @{ "Name" = "TimeSpan"; "Type" = "TimeSpan" }

    "Guid" = @{ "Name" = "Guid"; "Type" = "Guid" }
    "BigInteger" = @{ "Name" = "BigInteger"; "Type" = "System.Numerics.BigInteger" }

    "Byte" = @{ "Name" = "Byte"; "Type" = "byte" }
    "SByte" = @{ "Name" = "SByte"; "Type" = "sbyte" }

    "Int16" = @{ "Name" = "Int16"; "Type" = "short" }
    "UInt16" = @{ "Name" = "UInt16"; "Type" = "ushort" }

    "Int32" = @{ "Name" = "Int32"; "Type" = "int" }
    "UInt32" = @{ "Name" = "UInt32"; "Type" = "uint" }

    "Int64" = @{ "Name" = "Int64"; "Type" = "long" }
    "UInt64" = @{ "Name" = "UInt64"; "Type" = "ulong" }

    "Float" = @{ "Name" = "Float"; "Type" = "float" }
    "Double" = @{ "Name" = "Double"; "Type" = "double" }
    "Decimal" = @{ "Name" = "Decimal"; "Type" = "decimal" }
}

#----------------------------------------------------------------------------
# Per-type facts that decide what the generated test data expects.
#
# These used to be computed in the generated code itself, by comparing the type's own name as a
# string at run time ("__Type__".StartsWith("U", ...)). Whether uint is signed is settled long
# before a line is generated, so they are decided here and substituted in as literals.
#
# Each list names the types the fact is true of; everything else gets the opposite. Any key added
# to a $build_data entry becomes a __Tag__ the template can use, so no engine change is needed.
#----------------------------------------------------------------------------

# byte is the odd one out - unsigned without a U in its name
$unsigned_types = @("Byte", "UInt16", "UInt32", "UInt64")

$fractional_types = @("Float", "Double", "Decimal")

# The types whose MaxValue + 1 is still representable, because it rounds back to MaxValue, rather
# than overflowing the way an exact type's does
$approximating_types = @("Float", "Double")

function Format-Bool {
    param([bool]$Value)

    return $Value.ToString().ToLowerInvariant()
}

foreach ($definition in @($build_data.GetEnumerator())) {
    $name = $definition.Value["Name"]

    $definition.Value["IsSigned"]                   = Format-Bool (-not ($unsigned_types -contains $name))
    $definition.Value["HasDecimalPlaces"]           = Format-Bool ($fractional_types -contains $name)
    $definition.Value["UsesExponentApproximations"] = Format-Bool ($approximating_types -contains $name)
}
