# NFSHT Wheel FFB

**Force feedback gratuito para *Need for Speed Heat Takedown* (arcade de Adrenaline, 2023) en timones de PC.**

Un plugin de BepInEx que lee la telemetría de dirección del propio juego *y* la física del carro, y la convierte en force feedback en cualquier timón DirectInput con FFB, usando SDL2. Sin membresías pagas ni lanzadores extra.

[Read in English](README.md)

---

## Qué se siente

| Situación | Efecto |
|---|---|
| Manejando | Centrado que se endurece con la velocidad |
| En curvas | Peso en contra de la curva (fuerza lateral) |
| Choques con carros, muros, cuando te embisten | Tirón hacia el lado del golpe + sacudida, según la fuerza |
| Objetos destructibles (conos, vallas) | Tirón que reporta el propio juego |
| Saltos y rampas | Volante liviano en el aire, golpe al aterrizar |
| Rozar muros o carros | Vibración mientras dure el contacto |
| Derrape / fuera de pista | Vibración con los valores del juego |

> La cabina original solo le manda al volante los golpes a objetos, los aterrizajes y la vibración del derrape; los choques contra carros y muros van al asiento neumático. Este plugin lee la física del carro para que esos choques también lleguen a tu volante.

## Requisitos

- *Need for Speed Heat Takedown* corriendo en **TeknoParrot** (la versión de TeknoParrot ya trae **BepInEx 5.x**, que es lo que usa este plugin).
- Un timón con force feedback compatible con DirectInput. Probado en **Logitech G920** (G HUB). Otros (G29, G923, Thrustmaster, Fanatec…) deberían funcionar pero no están probados; los reportes son bienvenidos.
- Windows de 64 bits.

## Instalación

1. Descarga el zip más reciente en [Releases](../../releases).
2. Extráelo en la **carpeta del juego** (donde está `Game.exe`). Debe quedar:
   ```
   <juego>\SDL2.dll
   <juego>\BepInEx\plugins\NFSHT.WheelFFB.dll
   ```
   Si ya tenías un `SDL2.dll` y un `SDL3.dll` copiados de `FFBBlaster\x64` de TeknoParrot, reemplaza `SDL2.dll` por el de este release (ver [Solución de problemas](docs/TROUBLESHOOTING.md#failed-loading-sdl3-library)).
3. En TeknoParrot → *Game Settings* de este juego: deja **FFB Blaster desactivado** y la opción **Force Feedback** del perfil **apagada**. Este plugin reemplaza ambos.
4. Juega. La primera vez se crea `BepInEx\config\latchdrift.nfsht.wheelffb.cfg`.

## Configuración

Todo está en `BepInEx\config\latchdrift.nfsht.wheelffb.cfg` (edítalo con el juego cerrado). Lo más usado:

| Ajuste | Por defecto | Qué hace |
|---|---|---|
| `MasterGain` | 100 | Fuerza general (0–100) |
| `DeviceName` | *(vacío)* | Parte del nombre del timón, ej. `G920`. Vacío = el primero con FFB |
| `SpringMin` / `SpringMax` | 0.2 / 0.8 | Centrado detenido / a velocidad máxima |
| `LateralGain` | 0.6 | Peso en curvas |
| `ImpactGain` | 1.0 | Tirón en choques con carros y muros |
| `LandGain` | 1.0 | Golpe al aterrizar |
| `VibGain` | 0.8 | Vibración de derrape / fuera de pista |
| `InvertLateral`, `InvertImpacts` | false | Invierte el sentido si en tu timón se siente al revés |

Lista completa (en inglés): [docs/CONFIGURATION.md](docs/CONFIGURATION.md).

## Compilar

Necesitas el [.NET SDK](https://dotnet.microsoft.com/download) y una copia del juego con BepInEx. No se necesitan paquetes NuGet: el proyecto compila contra los ensamblados del propio juego.

```bat
cd src
dotnet build -c Release -p:GameDir="D:\Juegos\NFS Heat Takedown"
```

## Créditos, aviso legal y licencia

Ver el [README en inglés](README.md#credits). Proyecto hecho por fans, sin fines comerciales, sin código ni recursos del juego. Licencia [MIT](LICENSE).
