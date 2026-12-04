# Proyecto Integrador - Censo Comunitario Rivera Hernández

Proyecto de la clase de Programación Móvil II. Consiste en un sistema completo para el levantamiento censal en la colonia Rivera Hernández de San Pedro Sula, dividido en una API REST en .NET 10 con SQL Server y una aplicación móvil Android hecha en .NET MAUI con soporte sin conexión usando SQLite.

## Estructura del repositorio

- `api/` - solución `CensoApi.slnx` con cinco proyectos siguiendo arquitectura limpia:
  - `Censo.Domain` - entidades `Persona`, `Sector`, `Usuario`, enumeraciones y validaciones de dominio sin dependencias externas.
  - `Censo.Application` - DTOs, interfaces de repositorios y servicios, reglas de negocio, validación de firma real JPEG o PNG en Base64 con límite de 1 MB y validación geográfica de Honduras.
  - `Censo.Infrastructure` - contexto de Entity Framework Core para SQL Server, configuraciones con Fluent API, migraciones, datos semilla automáticos, hash de contraseñas con BCrypt y generación de tokens JWT con vencimiento de 8 horas.
  - `Censo.Api` - controladores REST, middleware global de excepciones con ProblemDetails, documentación OpenAPI con Scalar y archivo `Censo.Api.http` para pruebas rápidas.
  - `Censo.Tests` - 13 pruebas unitarias en xUnit que prueban los casos de uso de la API y dos ViewModels de la app móvil usando servicios falsos.
- `app/CensoApp/` - aplicación Android en .NET MAUI dirigida a `net10.0-android` desde Android 8.0 API 26, usando MVVM estricto con CommunityToolkit.Mvvm, CommunityToolkit.Maui, sqlite-net-pcl, SkiaSharp, Microsoft.Maui.Controls.Maps y Plugin.LocalNotification.
- `capturas/` - capturas tomadas directamente desde el Google Pixel 10 Pro conectado por USB y de la documentación en Scalar.

## Requisitos previos

- SDK de .NET 10 con carga de trabajo `maui-android` y herramienta global `dotnet-ef`.
- OpenJDK 21 y Android SDK con `platform-tools`, `platforms;android-36` y `build-tools;36.0.0`.
- Podman o Docker para levantar la instancia local de SQL Server 2022.

## Credenciales semilla

Al arrancar la API por primera vez se aplican las migraciones y se insertan seis sectores - Central, Norte, Sur, Este, Oeste y Bordo - junto con tres usuarios:

| Rol | Usuario | Contraseña |
| --- | --- | --- |
| Administrador | `admin` | `Admin2026!` |
| Encuestador | `encuestador1` | `Censo2026!` |
| Encuestador | `encuestador2` | `Censo2026!` |

## Levantar la base de datos SQL Server

Usando Podman - con Docker el comando es igual cambiando `podman` por `docker`:

```bash
podman run -d --name censo-sqlserver \
  -e ACCEPT_EULA=Y \
  -e MSSQL_SA_PASSWORD="Censo2026!StrongPass" \
  -e MSSQL_PID=Express \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

## Correr la API

La configuración de desarrollo ya incluye la cadena de conexión local y la clave JWT en `appsettings.Development.json` y `appsettings.json` para que el proyecto pueda depurarse directo al clonar el repositorio. Si deseas usar otra instancia de SQL Server o una clave distinta, puedes sobreescribirla con User Secrets:

```bash
cd api/Censo.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=CensoRiveraHernandezDb;User Id=sa;Password=Censo2026!StrongPass;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Key" "CensoRiveraHernandez_SPS_2026_ClaveSecretaJWT_SuperSegura_9876543210!"
dotnet run --urls "http://0.0.0.0:5000"
```

La documentación interactiva queda disponible en `http://localhost:5000/scalar/v1` con soporte para autenticación Bearer JWT. Si se requiere aplicar migraciones de forma manual:

```bash
cd api
dotnet ef database update --project Censo.Infrastructure --startup-project Censo.Api
```

## Ejecutar pruebas unitarias

```bash
cd api
dotnet test CensoApi.slnx --verbosity normal
```

Las 13 pruebas cubren creación de personas y cálculo de edad, conflicto 409 por DNI duplicado, rechazo 413 por fotografía mayor a 1 MB, validación de coordenadas fuera de Honduras, restricción 403 cuando un encuestador intenta editar un registro ajeno o eliminar, borrado lógico como administrador, resumen estadístico, inicio de sesión y los ViewModels `LoginViewModel` y `PersonasListViewModel`.

## Compilar y firmar el APK en Release

Primero se genera el keystore propio dentro de `app/CensoApp`:

```bash
cd app/CensoApp
keytool -genkeypair -v -keystore censo-release.keystore -alias censo_key \
  -keyalg RSA -keysize 2048 -validity 10000 \
  -storepass "Censo2026!Key" -keypass "Censo2026!Key" \
  -dname "CN=Censo Comunitario, OU=Ingenieria en Sistemas, O=Proyecto Movil II, L=San Pedro Sula, ST=Cortes, C=HN"
```

Luego se compila el APK firmado para arquitectura ARM64:

```bash
dotnet publish -f net10.0-android -c Release \
  -p:AndroidPackageFormat=apk \
  -p:AndroidKeyStore=true \
  -p:AndroidSigningKeyStore="censo-release.keystore" \
  -p:AndroidSigningKeyAlias=censo_key \
  -p:AndroidSigningKeyPass="Censo2026!Key" \
  -p:AndroidSigningStorePass="Censo2026!Key" \
  -p:RuntimeIdentifier=android-arm64
```

El archivo generado queda en `app/CensoApp/bin/Release/net10.0-android/android-arm64/publish/hn.sps.censoriverahernandez-Signed.apk`.

El archivo de firma `app/CensoApp/censo-release.keystore` se mantiene incluido en el repositorio mediante excepción en `.gitignore` y además debe respaldarse fuera del equipo en un almacenamiento seguro junto con su alias `censo_key` y su contraseña para futuras actualizaciones del APK.

## Instalación y pruebas en teléfono físico por ADB

La URL base de la app está configurada en `http://127.0.0.1:5000` dentro de `app/CensoApp/Config/ApiConfig.cs`. Con el teléfono conectado por USB y depuración activa:

```bash
adb devices
adb reverse tcp:5000 tcp:5000
adb install -r app/CensoApp/bin/Release/net10.0-android/android-arm64/publish/hn.sps.censoriverahernandez-Signed.apk
```

Con `adb reverse` el teléfono se comunica directo con la API local por el cable USB sin depender de la IP de la red Wi-Fi.

## Notas técnicas de lo probado en el Google Pixel 10 Pro

- El inicio de sesión guarda el token JWT en SecureStorage y al volver a abrir la app salta directo a la lista mientras el token siga vigente.
- Al activar modo avión se muestra el banner naranja superior en todas las pantallas y los registros creados quedan en SQLite con estado `PendienteCrear` y etiqueta naranja en la lista.
- Al desactivar modo avión, la escucha de `IConnectivity.ConnectivityChanged` dispara la sincronización automática, envía los pendientes en orden cronológico, descarga cambios incrementales desde `/api/personas/cambios` y muestra la notificación local de cierre.
- En el mapa integrado con `Microsoft.Maui.Controls.Maps` se muestran los pines filtrables por sector. Para ver los mosaicos de calles de Google Maps en producción se debe reemplazar el valor de prueba en `com.google.android.geo.API_KEY` dentro de `Platforms/Android/AndroidManifest.xml` por una clave real de Google Cloud.

## Capturas de evidencia

- `capturas/00_scalar_api.png` - documentación OpenAPI en Scalar con esquema Bearer JWT.
- `capturas/01_login.png` - pantalla de inicio de sesión con botón para mostrar contraseña y recordar usuario.
- `capturas/02_lista_personas.png` - lista principal sincronizada con búsqueda, filtro por sector y acceso a resumen para administrador.
- `capturas/03_detalle_persona.png` - detalle de persona con fotografía, edad calculada, ubicación, teléfono y acciones según rol.
- `capturas/04_resumen_admin.png` - estadísticas totales por sector, sexo y rango de edad con exportación a CSV.
- `capturas/05_mapa_viviendas.png` - vista de mapa integrado con contador de pines y filtro por sector.
- `capturas/06_formulario_offline.png` - formulario de registro en modo avión con fotografía optimizada y banner sin conexión.
- `capturas/07_lista_offline_pendiente.png` - registro guardado localmente en SQLite con etiqueta Pendiente e indicador Sync.
- `capturas/08_pendientes_offline.png` - pantalla de registros pendientes antes de recuperar conexión.
- `capturas/09_pendientes_sincronizados.png` - pantalla de pendientes vacía tras la sincronización automática al recuperar red.
- `capturas/10_lista_sincronizada.png` - lista final con los tres registros ya sincronizados con SQL Server.

