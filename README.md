# Mireos

Mireos es un asistente de escritorio para Windows construido con .NET 8 y WPF. Combina chat mediante OpenRouter, comandos de voz con Whisper, un avatar animado y acciones locales sobre archivos y el sistema.

## Funciones principales

- Chat en español mediante OpenRouter.
- Dictado manteniendo pulsada la tecla `Insert`.
- Avatar animado con movimiento y reacciones.
- Apertura de aplicaciones, archivos y carpetas.
- Organización de fotos por fecha y de Descargas/Escritorio por tipo.
- Detección de duplicados mediante SHA-256 sin borrar archivos.
- Capturas de pantalla, volumen, reproducción multimedia y búsquedas web.
- Acciones del sistema protegidas por validación y confirmación.
- Sugerencias proactivas sobre Escritorio, Descargas e Imágenes.

## Requisitos

- Windows 10 u 11 de 64 bits.
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) para ejecutar la distribución publicada.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) para compilar.
- Una clave de OpenRouter.

La primera inicialización de voz descarga el modelo Whisper configurado a `%LOCALAPPDATA%\Mireos\models`. El modelo y las grabaciones temporales no se guardan dentro del repositorio.

## Configuración segura de OpenRouter

Las claves no se guardan en `appsettings.json`. Mireos lee la clave desde la variable de entorno de usuario `MIREOS_OPENROUTER_API_KEY`.

Desde PowerShell:

```powershell
.\scripts\configure-openrouter.ps1
```

El script solicita la clave de forma oculta y la guarda como variable de entorno del usuario. Hay que reiniciar Mireos después de cambiarla.

Para eliminar la clave guardada:

```powershell
[Environment]::SetEnvironmentVariable('MIREOS_OPENROUTER_API_KEY', $null, 'User')
```

Nunca escribas una clave real en un archivo versionado. Si una clave llega a publicarse, revócala inmediatamente en OpenRouter y crea otra.

## Compilar y ejecutar

```powershell
dotnet restore .\DesktopAssistant.sln
dotnet build .\DesktopAssistant.sln -c Release --no-restore
dotnet run --project .\src\DesktopAssistant.UI\DesktopAssistant.UI.csproj -c Release
```

## Publicar para Windows x64

La publicación recomendada es dependiente del framework y utiliza varios archivos. No incrusta toda la aplicación en un único ejecutable:

```powershell
.\scripts\publish.ps1
```

El resultado se genera en `publish\Mireos-win-x64\`. Hay que distribuir la carpeta completa; mover únicamente `Mireos.exe` hará que la aplicación deje de funcionar.

## Estructura

- `DesktopAssistant.UI`: aplicación WPF, composición de servicios y chat.
- `DesktopAssistant.AI`: OpenRouter, memoria y respuesta estructurada.
- `DesktopAssistant.Actions`: acciones locales y validaciones de seguridad.
- `DesktopAssistant.Avatar`: animación y movimiento del avatar.
- `DesktopAssistant.Proactive`: reglas de sugerencias.
- `DesktopAssistant.Infrastructure`: voz y persistencia local.
- `DesktopAssistant.SystemIntegration`: integración con Windows.
- `DesktopAssistant.Application`: orquestación de conversación y acciones.
- `DesktopAssistant.Core` y `DesktopAssistant.Shared`: contratos, modelos y utilidades.

## Seguridad

Consulta [SECURITY.md](SECURITY.md) antes de publicar cambios relacionados con credenciales o acciones destructivas.
