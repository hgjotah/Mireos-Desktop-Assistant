# Seguridad

## Credenciales

- No guardes claves, tokens, contraseñas ni certificados en el repositorio.
- Configura OpenRouter mediante `MIREOS_OPENROUTER_API_KEY`.
- Los archivos locales de secretos y credenciales están excluidos por `.gitignore`.
- Revisa los cambios antes de cada commit y activa el análisis de secretos de GitHub.
- Una clave que haya aparecido alguna vez en un archivo público debe revocarse; borrarla en un commit posterior no la elimina del historial.

## Acciones locales

Los manejadores validan rutas y solicitan confirmación para borrados, movimientos, organización masiva, vaciado de papelera, apagado y reinicio. La detección de duplicados es de solo lectura.

Si encuentras un problema de seguridad, no publiques datos sensibles en una incidencia pública. Comunícalo de forma privada al responsable del repositorio.
