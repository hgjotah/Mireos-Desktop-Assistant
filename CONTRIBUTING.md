# Contribuir

1. Crea una rama a partir de `main`.
2. No incluyas `bin`, `obj`, `publish`, modelos Whisper ni credenciales.
3. Ejecuta `dotnet build DesktopAssistant.sln -c Release` antes de enviar cambios.
4. Comprueba dependencias con `dotnet list DesktopAssistant.sln package --vulnerable --include-transitive`.
5. Describe el comportamiento visible y las validaciones de seguridad en el pull request.

Las acciones nuevas deben implementar `IActionHandler`, validar todos los parámetros y marcar como obligatoria la confirmación cuando modifiquen o eliminen datos.
