# NFSHT Wheel FFB

Force feedback para Need for Speed Heat Takedown (el arcade de Adrenaline de 2023) en timones de PC, corriendo en TeknoParrot. Gratis y de código abierto.

[Read in English](README.md)

## Por qué existe esto

Juego arcades de carreras en casa con un Logitech G920. Heat Takedown corre muy bien en TeknoParrot, pero la única opción de force feedback para este juego está dentro de la membresía paga de FFB Blaster, y sin eso el timón queda muerto. Así que le dediqué unas cuantas noches al juego y escribí mi propio plugin.

En el camino descubrí que la cabina original le manda muy pocas cosas al timón (golpes a conos y vallas, aterrizajes de saltos, vibración del derrape). Los choques contra otros carros y contra los muros van al asiento neumático. Como casi nadie tiene un asiento que se mueva en la casa, el plugin también lee la física del carro, así que esos choques también se sienten en el timón.

## Qué se siente

- Un centrado que se pone más pesado entre más rápido vas
- Peso en las curvas
- Un tirón hacia el lado del golpe cuando chocas un carro o un muro, o cuando te embisten, según qué tan duro fue
- Los golpes a objetos (conos, vallas) que reporta el juego
- El timón se pone liviano en el aire y sientes el golpe al aterrizar
- Vibración mientras vas rozando muros o carros
- Vibración de derrape y fuera de pista con los valores del propio juego

## Qué necesitas

- Need for Speed Heat Takedown corriendo en TeknoParrot. La versión de TeknoParrot ya trae BepInEx 5, que es lo que usa el plugin.
- Un timón con force feedback que funcione con DirectInput. Yo lo probé en mi G920 con G HUB. Otros (G29, G923, Thrustmaster, Fanatec...) deberían funcionar, pero no los tengo para probar, así que cuéntame cómo te va.
- Windows de 64 bits.

## Instalación

1. Baja el zip en [Releases](../../releases).
2. Extrae todo en la carpeta del juego, la que tiene `Game.exe`. Debe quedar `SDL2.dll` al lado de `Game.exe` y `NFSHT.WheelFFB.dll` dentro de `BepInEx\plugins`.
3. En TeknoParrot, entra a Game Settings de este juego y deja apagados FFB Blaster y Force Feedback. Si no, dos cosas se pelean el timón.
4. A jugar.

Si ya habías copiado `SDL2.dll` y `SDL3.dll` de la carpeta `FFBBlaster\x64` de TeknoParrot, reemplaza el `SDL2.dll` por el del zip. El de TeknoParrot es una capa de compatibilidad que necesita SDL3 y con mi timón nunca funcionó bien (más detalles en [Troubleshooting](docs/TROUBLESHOOTING.md)).

## Ajustes

Después de la primera partida aparece `BepInEx\config\latchdrift.nfsht.wheelffb.cfg`. Edítalo con el juego cerrado. Los valores por defecto son los que mejor se sintieron en mi G920. Los que seguramente vas a tocar primero:

- `MasterGain` (0 a 100) para la fuerza general
- `ImpactGain` para los choques y `LandGain` para los saltos
- `LateralGain` para el peso en las curvas
- `InvertLateral` / `InvertImpacts` si en tu timón algo jala para el lado contrario
- `DeviceName` si tienes más de un dispositivo con force feedback conectado, por ejemplo `G29`

Lo demás está explicado en [docs/CONFIGURATION.md](docs/CONFIGURATION.md) (en inglés). Si pones `DebugStats = true`, el plugin escribe los valores del juego en `BepInEx\LogOutput.log` cada pocos segundos, y eso ayuda mucho para calibrar.

## Compilarlo tú mismo

Necesitas el .NET SDK y una copia del juego con BepInEx. No hacen falta paquetes NuGet, compila contra las DLL del propio juego:

```
cd src
dotnet build -c Release -p:GameDir="D:\Juegos\NFS Heat Takedown"
```

La DLL queda en `src\bin\Release`.

## Llevarlo a otros juegos

Traté de dejar todo lo propio del NFS en un solo archivo (`src/GameHooks.cs`). La parte de SDL2 (`src/SdlHaptic.cs`) no sabe nada del juego, así que se puede reutilizar en otros arcades de carreras hechos en Unity. Dejé por escrito cómo funciona y lo que fui aprendiendo en [docs/HOW_IT_WORKS.md](docs/HOW_IT_WORKS.md) y [docs/PORTING.md](docs/PORTING.md). Si lo adaptas a otro juego, me encantaría saberlo.

## Gracias

A Boomslang y a todos los del [FFB Arcade Plugin](https://github.com/Boomslangnz/FFBArcadePlugin). Verlo funcionar en Mario Kart DX fue lo que me animó a intentar esto. También a [SDL](https://www.libsdl.org/), [BepInEx](https://github.com/BepInEx/BepInEx) y [Harmony](https://github.com/pardeike/Harmony).

## La parte aburrida

Es un proyecto de fan, sin fines comerciales. No tiene relación con Electronic Arts, Adrenaline Amusements ni TeknoParrot. Aquí no hay código ni recursos del juego, el plugin solo habla con el juego mientras corre, así que necesitas tu propia copia del juego.

Licencia MIT, ver [LICENSE](LICENSE).
