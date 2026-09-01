[CmdletBinding()]
param()

$secureKey = Read-Host 'Introduce tu nueva clave de OpenRouter' -AsSecureString
$keyPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureKey)

try {
    $plainKey = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($keyPointer)
    if ([string]::IsNullOrWhiteSpace($plainKey)) {
        throw 'La clave no puede estar vacía.'
    }

    [Environment]::SetEnvironmentVariable('MIREOS_OPENROUTER_API_KEY', $plainKey.Trim(), 'User')
    Write-Host 'Clave guardada en las variables de entorno del usuario. Reinicia Mireos.' -ForegroundColor Green
}
finally {
    if ($keyPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($keyPointer)
    }
    $plainKey = $null
}
